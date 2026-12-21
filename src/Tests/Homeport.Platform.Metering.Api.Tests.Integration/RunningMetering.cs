// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Homeport.Platform.Metering.Api.Messaging;
using Homeport.Platform.Metering.Infrastructure.Persistence;
using Homeport.Shared.Authentication;
using Homeport.Shared.Internal.Platform.Metering;
using Homeport.Testing.Containers;
using JasperFx.CodeGeneration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenTelemetry.Trace;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Wolverine;
using Wolverine.RabbitMQ;
using Wolverine.Tracking;

namespace Homeport.Platform.Metering.Api.Tests.Integration;

/// <summary>
/// Metering in memory, against a throwaway PostgreSQL prepared by
/// <c>deploy/postgres/init/init-homeport.sh</c> and migrated by
/// <c>migrate</c>, and a throwaway RabbitMQ, with a stand-in for the gateway
/// that publishes <see cref="UsageRecorded"/> the way the gateway does and
/// signs tokens for metering, its JWKS served on a local port. Needs a
/// running Docker.
/// </summary>
public sealed class RunningMetering : IAsyncLifetime
{
    private const string Database = "homeport";

    private const string OwnerRole = "metering_owner";

    private const string AppRole = "metering_app";

    private const string AdminRole = "metering_admin";

    private const string OwnerPassword = "owner-password";

    private const string AppPassword = "app-password";

    private const string AdminPassword = "admin-password";

    private const string InitScript = "init-homeport.sh";

    private const string InitDirectory = "/docker-entrypoint-initdb.d/";

    private const string TenantSetting = "homeport.tenant_id";

    private const string LocalAddress = "http://127.0.0.1:0";

    private const string KeyId = "test";

    private const UnixFileModes Executable =
        UnixFileModes.UserRead | UnixFileModes.UserExecute
        | UnixFileModes.GroupRead | UnixFileModes.GroupExecute
        | UnixFileModes.OtherRead | UnixFileModes.OtherExecute;

    // Long enough for a cold start of the handler; a delivery takes milliseconds.
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(30);

    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder(ContainerImages.Postgres)
        .WithDatabase(Database)
        .WithEnvironment("METERING_OWNER_PASSWORD", OwnerPassword)
        .WithEnvironment("METERING_APP_PASSWORD", AppPassword)
        .WithEnvironment("METERING_ADMIN_PASSWORD", AdminPassword)
        // The script prepares every service's schema; this fixture uses only metering's.
        .WithEnvironment("CONTROL_PLANE_OWNER_PASSWORD", OwnerPassword)
        .WithEnvironment("CONTROL_PLANE_APP_PASSWORD", AppPassword)
        .WithResourceMapping(FilePath.Of(Path.Combine(AppContext.BaseDirectory, InitScript)), DirectoryPath.Of(InitDirectory), fileMode: Executable)
        .Build();

    private readonly RabbitMqContainer rabbitMq = new RabbitMqBuilder(ContainerImages.RabbitMq).Build();

    private readonly ECDsa gatewayKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private WebApplication? jwks;
    private WebApplicationFactory<Program>? metering;
    private readonly RecordedSpans spans = new();
    private IHost? gateway;

    private WebApplicationFactory<Program> Metering =>
        metering ?? throw new InvalidOperationException("Metering has not been started.");

    private IHost Gateway => gateway ?? throw new InvalidOperationException("The gateway stand-in has not been started.");

    /// <summary>The spans metering's tracer provider has ended.</summary>
    internal RecordedSpans Spans => spans;

    /// <summary>Metering's services.</summary>
    internal IServiceProvider Services => Metering.Services;

    /// <summary>A client of metering that sends <paramref name="token"/> as bearer token, or none.</summary>
    internal HttpClient CreateClient(string? token = null)
    {
        var client = Metering.CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);
        }

        return client;
    }

    /// <summary>
    /// A second metering whose admin connection signs in with
    /// <paramref name="adminPassword"/>, on the same database, with its
    /// broker transport switched off so it takes no message from the first.
    /// </summary>
    internal WebApplicationFactory<Program> WithAdminPassword(string adminPassword)
    {
        return Metering.WithWebHostBuilder(host => host
            .UseSetting($"ConnectionStrings:{MeteringPersistenceExtensions.AdminConnectionName}", ConnectionString(AdminRole, adminPassword))
            .ConfigureTestServices(services => services.DisableAllExternalWolverineTransports()));
    }

    /// <summary>
    /// A caller token as the gateway forwards a client's request (ADR-0019):
    /// for <paramref name="tenantId"/>, granting <paramref name="scopes"/>.
    /// </summary>
    internal string CallerToken(Guid tenantId, IReadOnlyList<string> scopes, string audience = MeteringService.Audience)
    {
        return Token(audience, new Dictionary<string, object>
        {
            [GatewayTokens.SubjectClaim] = "local-client",
            [GatewayTokens.TenantIdClaim] = tenantId.ToString(),
            [GatewayTokens.ClientIdClaim] = "local-client",
            [GatewayTokens.ScopeClaim] = string.Join(GatewayTokens.ScopeSeparator, scopes),
        });
    }

    /// <summary>
    /// A caller token as the gateway forwards the operator (ADR-0020): subject
    /// <paramref name="subject"/>, scope <c>admin</c>, no tenant.
    /// </summary>
    internal string OperatorToken(string subject)
    {
        return Token(MeteringService.Audience, new Dictionary<string, object>
        {
            [GatewayTokens.SubjectClaim] = subject,
            [GatewayTokens.NameClaim] = "Olivia Operator",
            [GatewayTokens.ScopeClaim] = GatewayTokens.AdminScope,
        });
    }

    /// <summary>The audit entries of <paramref name="subject"/>, read as the app role.</summary>
    internal async Task<long> AuditEntriesOfAsync(string subject)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(AppRole, AppPassword));
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand("SELECT count(*) FROM metering.audit_entries WHERE \"OperatorSubject\" = @subject", connection);
        count.Parameters.AddWithValue("subject", subject);
        return (long)(await count.ExecuteScalarAsync())!;
    }

    /// <summary>
    /// Adds a read of <paramref name="target"/> by <paramref name="subject"/>
    /// at <paramref name="occurredAt"/> to the audit log, as the app role.
    /// </summary>
    internal async Task<Guid> AddAuditEntryAsync(string subject, DateTime occurredAt, string target)
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(ConnectionString(AppRole, AppPassword));
        await connection.OpenAsync();
        await using var insert = new NpgsqlCommand(
            "INSERT INTO metering.audit_entries (\"Id\", \"OccurredAt\", \"OperatorSubject\", \"OperatorName\", \"Action\", \"Target\", \"Summary\") "
            + "VALUES (@id, @occurredAt, @subject, 'Olivia Operator', 'usage.read', @target, 'Read the usage.')",
            connection);
        insert.Parameters.AddWithValue("id", id);
        insert.Parameters.AddWithValue("occurredAt", occurredAt);
        insert.Parameters.AddWithValue("subject", subject);
        insert.Parameters.AddWithValue("target", target);
        await insert.ExecuteNonQueryAsync();
        return id;
    }

    /// <summary>A service token, as the gateway calls metering as itself (ADR-0014).</summary>
    internal string ServiceToken()
    {
        return Token(MeteringService.Audience, new Dictionary<string, object>
        {
            [GatewayTokens.SubjectClaim] = GatewayTokens.GatewaySubject,
        });
    }

    /// <summary>
    /// Publishes <paramref name="message"/> as the gateway does and returns once
    /// metering has handled it.
    /// </summary>
    internal async Task PublishAsync(UsageRecorded message)
    {
        await Gateway.TrackActivity()
            .AlsoTrack(Metering.Services)
            .IncludeExternalTransports()
            .Timeout(DeliveryTimeout)
            .PublishMessageAndWaitAsync(message);
    }

    /// <summary>
    /// The hourly and daily quantity of <paramref name="tenantId"/>, read as the
    /// app role with the tenant set, as the service reads it.
    /// </summary>
    internal async Task<(long Hourly, long Daily)> QuantitiesAsync(Guid tenantId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString(AppRole, AppPassword));
        await connection.OpenAsync();
        await using (var set = new NpgsqlCommand($"SELECT set_config('{TenantSetting}', @tenant, false)", connection))
        {
            set.Parameters.AddWithValue("tenant", tenantId.ToString());
            await set.ExecuteNonQueryAsync();
        }

        await using var sum = new NpgsqlCommand(
            "SELECT (SELECT coalesce(sum(\"Quantity\"), 0) FROM metering.\"UsageHourly\"), (SELECT coalesce(sum(\"Quantity\"), 0) FROM metering.\"UsageDaily\")",
            connection);
        await using var reader = await sum.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt64(0), reader.GetInt64(1));
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(postgres.StartAsync(), rabbitMq.StartAsync());

        var jwksBuilder = WebApplication.CreateSlimBuilder();
        jwksBuilder.WebHost.UseUrls(LocalAddress);
        jwks = jwksBuilder.Build();
        var document = JsonSerializer.Serialize(new JsonWebKeySetResponse([PublicJsonWebKey.FromKey(gatewayKey, KeyId)]));
        jwks.Run(context => context.Response.WriteAsync(document));
        await jwks.StartAsync();

        if (await MigrateCommand.RunAsync([$"--ConnectionStrings:{MigrateCommand.OwnerConnectionName}={ConnectionString(OwnerRole, OwnerPassword)}"]) != 0)
        {
            throw new InvalidOperationException("migrate failed; its log says why.");
        }

        metering = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(host => host
                .UseSetting($"ConnectionStrings:{MeteringPersistenceExtensions.AppConnectionName}", ConnectionString(AppRole, AppPassword))
                .UseSetting($"ConnectionStrings:{MeteringPersistenceExtensions.AdminConnectionName}", ConnectionString(AdminRole, AdminPassword))
                .UseSetting($"ConnectionStrings:{MeteringMessagingExtensions.ConnectionName}", rabbitMq.GetConnectionString())
                .UseSetting($"{GatewayTokenOptions.SectionName}:{nameof(GatewayTokenOptions.JwksUri)}", $"{jwks.Urls.Single()}{GatewayTokens.JwksPath}")
                .ConfigureTestServices(services => services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(spans))));

        // Starts metering, so its queue exists before anything is published.
        _ = metering.Services;

        var builder = Host.CreateApplicationBuilder();
        builder.UseWolverine(options =>
        {
            // Like the gateway: it only publishes, so there is no code to generate.
            options.CodeGeneration.TypeLoadMode = TypeLoadMode.Static;
            options.UseRabbitMq(new Uri(rabbitMq.GetConnectionString()))
                .AutoProvision()
                .DeclareExchange(UsageMessaging.Exchange, exchange => exchange.ExchangeType = ExchangeType.Fanout);
            options.PublishMessage<UsageRecorded>().ToRabbitExchange(UsageMessaging.Exchange);
        });
        gateway = builder.Build();
        await gateway.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (gateway is not null)
        {
            await gateway.StopAsync();
            gateway.Dispose();
        }

        if (metering is not null)
        {
            await metering.DisposeAsync();
        }

        if (jwks is not null)
        {
            await jwks.StopAsync();
            await jwks.DisposeAsync();
        }

        gatewayKey.Dispose();
        await Task.WhenAll(postgres.DisposeAsync().AsTask(), rabbitMq.DisposeAsync().AsTask());
    }

    private string Token(string audience, Dictionary<string, object> claims)
    {
        var now = TimeProvider.System.GetUtcNow().UtcDateTime;

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = GatewayTokens.Issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + GatewayTokens.MaximumLifetime,
            SigningCredentials = new SigningCredentials(new ECDsaSecurityKey(gatewayKey) { KeyId = KeyId }, GatewayTokens.SigningAlgorithm),
        });
    }

    private string ConnectionString(string role, string password)
    {
        return new NpgsqlConnectionStringBuilder(postgres.GetConnectionString())
        {
            Username = role,
            Password = password,
        }.ConnectionString;
    }
}
