// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Platform.Metering.Api.Authentication;
using Homeport.Platform.Metering.Api.Errors;
using Homeport.Platform.Metering.Api.Export;
using Homeport.Platform.Metering.Api.Messaging;
using Homeport.Platform.Metering.Application;
using Homeport.Platform.Metering.Infrastructure.Persistence;
using Homeport.Shared.Authentication;
using Homeport.Shared.Internal.Authorization;
using Homeport.Shared.Internal.Platform.Metering;
using Homeport.Shared.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Homeport.Platform.Metering.Api;

/// <summary>
/// Metering: consumes the gateway's usage events and aggregates them per
/// tenant, module, meter, hour and day, each event exactly once (ADR-0007),
/// exports a tenant's own usage to the gateway's forwarded requests, and the
/// usage of every tenant to the operator (ADR-0020).
/// </summary>
public sealed class Program
{
    /// <summary>Not static, so the integration tests can name it as their entry point.</summary>
    private Program()
    {
    }

    /// <summary>
    /// Runs metering, or with <c>migrate</c> or <c>codegen</c> as the first
    /// argument the <see cref="MigrateCommand"/> or the <see cref="CodegenCommand"/>.
    /// </summary>
    /// <returns>The process exit code.</returns>
    public static async Task<int> Main(string[] args)
    {
        if (args is [MigrateCommand.Name, .. var rest])
        {
            return await MigrateCommand.RunAsync(rest);
        }

        if (args is [CodegenCommand.Name, ..])
        {
            return await CodegenCommand.RunAsync(args);
        }

        var app = Build(args);
        app.Lifetime.ApplicationStarted.Register(() => app.Logger.LogInformation("Metering started on {Urls}", app.Urls));
        await app.RunAsync();
        return 0;
    }

    /// <summary>Builds the web host of metering, configured from <paramref name="args"/>.</summary>
    internal static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();
        builder.AddMeteringPersistence(MeteringPersistenceExtensions.AppConnectionName);
        builder.AddMeteringAdministration();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<UsageRecording>();
        builder.Services.AddScoped<UsageExport>();
        builder.Services.AddScoped<UsageAdministration>();
        builder.AddMeteringMessaging();

        // Only the gateway's tokens for metering; the export also needs the
        // tenant and scope of a caller token (ADR-0019), the admin endpoint
        // the operator's caller token (ADR-0020).
        builder.Services.AddGatewayTokenAuthentication(MeteringService.Audience);
        builder.Services.AddSingleton<IAuthorizationHandler, UsageReaderHandler>();
        builder.Services.AddPlatformPolicies()
            .AddPolicy(UsageReaderRequirement.Policy, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new UsageReaderRequirement()));
        builder.Services.AddOpenApi();
        builder.Services.AddControllers(options => options.OutputFormatters.Add(new UsageCsvOutputFormatter()));
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<IConfigureOptions<ProblemDetailsOptions>, MeteringProblemDetails>();

        var app = builder.Build();

        // In front of everything else: an exception, and an error status without
        // a body, become Problem Details.
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.MapDefaultEndpoints();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        // Behind the default policy: only a token of the gateway's for metering
        // reads it, a service token included (ADR-0014).
        app.MapOpenApi(MeteringService.OpenApiPath)
            .RequireAuthorization();

        return app;
    }
}
