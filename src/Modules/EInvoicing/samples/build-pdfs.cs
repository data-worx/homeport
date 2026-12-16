// SPDX-License-Identifier: AGPL-3.0-or-later

#:project ../../../Tests/Homeport.Testing/Homeport.Testing.csproj

using Homeport.Testing.EInvoicing;

namespace Homeport.Modules.EInvoicing.Samples;

/// <summary>
/// Writes the sample PDFs of the e-invoicing module from their XML, as
/// <see cref="SamplePdfs"/> lists them. Run it after changing a sample XML a
/// PDF carries: <c>dotnet run --file src/Modules/EInvoicing/samples/build-pdfs.cs</c>.
/// </summary>
internal static class Program
{
    /// <summary>Writes every sample PDF and names each on the console.</summary>
    private static void Main()
    {
        // The directory of this file, which .NET sets for an app run with
        // dotnet run --file.
        var samples = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
        foreach (var pdf in SamplePdfs.All)
        {
            File.WriteAllBytes(Path.Combine(samples, pdf.Path), SamplePdfs.Build(pdf, samples));
            Console.WriteLine($"wrote {pdf.Path}");
        }
    }
}
