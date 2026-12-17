// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Homeport.Testing;
using Homeport.Testing.EInvoicing;

namespace Homeport.Modules.EInvoicing.Api.Tests.Integration.Controllers;

/// <summary>
/// The samples in <c>src/Modules/EInvoicing/samples/</c>: every one is
/// answered as its <c>README.md</c> says, and every PDF is what its generator
/// builds from its XML.
/// </summary>
public sealed class ValidationControllerSamplesTests
{
    private const string None = "—";

    private static readonly string Samples = Path.Combine(RepositoryRoot.Find(), SamplePdfs.Directory);

    private static readonly string[] SampleDirectories = ["valid", "invalid"];

    public static TheoryData<string> Files => new(SampleDirectories
        .SelectMany(directory => Directory.EnumerateFiles(Path.Combine(Samples, directory)))
        .Select(file => Path.GetRelativePath(Samples, file).Replace('\\', '/'))
        .Order(StringComparer.Ordinal));

    public static TheoryData<string> Pdfs => new(SamplePdfs.All.Select(pdf => pdf.Path));

    public sealed class Validate(EInvoicingBehindGateway module) : IClassFixture<EInvoicingBehindGateway>
    {
        private const string ValidatePath = "/v1/validate";
        private const string ProblemsSegment = "/problems/";

        [Theory]
        [MemberData(nameof(Files), MemberType = typeof(ValidationControllerSamplesTests))]
        public async Task Answers_A_Sample_As_Its_Readme_Says(string file)
        {
            var expected = Readme().GetValueOrDefault(file, $"no row for {file} in samples/README.md");

            var actual = await ResultOfAsync(file);

            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Lists_No_Sample_That_Does_Not_Exist()
        {
            var missing = Readme().Keys.Where(file => !File.Exists(Path.Combine(Samples, file)));

            Assert.Empty(missing);
        }

        // The README's rows: | `<file>` | <shows> | <status> | <verdict> | <findings or problem> |
        private static Dictionary<string, string> Readme() => File.ReadAllLines(Path.Combine(Samples, "README.md"))
            .Where(line => line.StartsWith("| `", StringComparison.Ordinal))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .ToDictionary(cells => cells[1].Trim('`'), cells => $"{cells[3]} {cells[4]} {cells[5]}");

        private async Task<string> ResultOfAsync(string file)
        {
            using var content = new ByteArrayContent(await File.ReadAllBytesAsync(Path.Combine(Samples, file)));
            content.Headers.ContentType = new MediaTypeHeaderValue(file.EndsWith(".pdf", StringComparison.Ordinal) ? "application/pdf" : "application/xml");

            using var response = await module.CreateClient().PostAsync(ValidatePath, content);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var status = ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);

            if (!response.IsSuccessStatusCode)
            {
                var type = body.RootElement.GetProperty("type").GetString()!;

                return $"{status} {None} {type[(type.IndexOf(ProblemsSegment, StringComparison.Ordinal) + ProblemsSegment.Length)..]}";
            }

            var verdict = body.RootElement.GetProperty("verdict").GetString();
            var rules = body.RootElement.GetProperty("findings").EnumerateArray().Select(finding => finding.GetProperty("rule").GetString()).ToList();

            return $"{status} {verdict} {(rules.Count == 0 ? None : string.Join(", ", rules))}";
        }
    }

    public sealed class Build
    {
        [Theory]
        [MemberData(nameof(Pdfs), MemberType = typeof(ValidationControllerSamplesTests))]
        public void Writes_The_Committed_Pdf(string path)
        {
            var pdf = SamplePdfs.All.Single(candidate => candidate.Path == path);

            var built = SamplePdfs.Build(pdf, Samples);

            Assert.Equal(File.ReadAllBytes(Path.Combine(Samples, path)), built);
        }
    }
}
