// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Platform.Metering.Api.Messaging;
using Homeport.Platform.Metering.Infrastructure.Persistence;
using JasperFx;

namespace Homeport.Platform.Metering.Api;

/// <summary>
/// <c>codegen</c>: hands the arguments to Wolverine's code generation, so
/// <c>codegen write</c> writes the handler code metering loads at start-up
/// into <c>Internal/Generated</c>. Nothing else of Wolverine's command line
/// is reachable.
/// </summary>
/// <remarks>
/// Generating connects to nothing, so the connection strings metering needs
/// to be built are placeholders unless configuration sets them.
/// </remarks>
internal static class CodegenCommand
{
    /// <summary>The first argument that runs this command instead of the service.</summary>
    internal const string Name = "codegen";

    private const string UnusedDatabase = "Host=unused";

    private const string UnusedBroker = "amqp://unused";

    /// <summary>Runs the command; returns the process exit code.</summary>
    /// <param name="args">The whole command line, <see cref="Name"/> first.</param>
    internal static async Task<int> RunAsync(string[] args)
    {
        await using var app = Build(args);
        return await app.RunJasperFxCommands(args);
    }

    /// <summary>Builds metering as code generation sees it, without starting it.</summary>
    /// <param name="args">The command line, as configuration.</param>
    internal static WebApplication Build(string[] args)
    {
        string[] placeholders =
        [
            $"--ConnectionStrings:{MeteringPersistenceExtensions.AppConnectionName}={UnusedDatabase}",
            $"--ConnectionStrings:{MeteringPersistenceExtensions.AdminConnectionName}={UnusedDatabase}",
            $"--ConnectionStrings:{MeteringMessagingExtensions.ConnectionName}={UnusedBroker}",
        ];

        return Program.Build([.. placeholders, .. args]);
    }
}
