// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Testing;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Model;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Homeport.Platform.Metering.Api.Tests.Integration;

public sealed class CodegenCommandTests
{
    public sealed class Build
    {
        // Where codegen write puts the handler code, relative to the repository root.
        private static readonly string Committed = Path.Combine(
            "src", "Platform", "Metering", "Homeport.Platform.Metering.Api", "Internal", "Generated");

        // Metering loads only pre-generated handler code (TypeLoadMode.Static),
        // so committed code that no longer matches its handlers runs stale.
        // On a failure, regenerate it as docs/architecture/metering.md says.
        [Fact]
        public async Task Generates_The_Committed_Handler_Code()
        {
            var expected = Path.Combine(RepositoryRoot.Find(), Committed);
            var generated = Directory.CreateTempSubdirectory();
            await using var app = CodegenCommand.Build([]);
            app.Services.GetRequiredService<WolverineOptions>().CodeGeneration.GeneratedCodeOutputPath = generated.FullName;

            var builder = new DynamicCodeBuilder(app.Services, [.. app.Services.GetServices<ICodeFileCollection>()])
            {
                ServiceVariableSource = app.Services.GetService<IServiceVariableSource>(),
            };

            builder.WriteGeneratedCode(_ => { });

            Assert.Equal(Snapshot(expected), Snapshot(generated.FullName));
        }

        private static Dictionary<string, string> Snapshot(string directory) =>
            Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
                .ToDictionary(
                    file => Path.GetRelativePath(directory, file).Replace('\\', '/'),
                    file => File.ReadAllText(file).ReplaceLineEndings("\n"));
    }
}
