// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Homeport.Testing.EInvoicing;

/// <summary>
/// The hybrid PDFs among the samples of the e-invoicing module, in
/// <c>src/Modules/EInvoicing/samples/</c>: which XML each carries and which
/// profile its XMP metadata declares. The samples' generator writes them from
/// here, and a test asserts that the committed files equal what it builds.
/// </summary>
public static class SamplePdfs
{
    /// <summary>The samples directory, relative to the repository root.</summary>
    public static readonly string Directory = Path.Combine("src", "Modules", "EInvoicing", "samples");

    /// <summary>Every sample PDF, by its path below <see cref="Directory"/>.</summary>
    public static IReadOnlyList<SamplePdf> All { get; } =
    [
        new("valid/factur-x-basic.pdf", "valid/factur-x-basic.cii.xml", "factur-x.xml", "BASIC"),
        new("valid/factur-x-en16931.pdf", "valid/en16931-invoice.cii.xml", "factur-x.xml", "EN 16931"),
        new("valid/factur-x-xrechnung.pdf", "valid/xrechnung-3.0-invoice.cii.xml", "xrechnung.xml", "XRECHNUNG"),
        new("invalid/xmp-profile-mismatch.pdf", "valid/xrechnung-3.0-invoice.cii.xml", "factur-x.xml", "BASIC"),
        new("invalid/pdf-without-invoice.pdf", null, null, null),
    ];

    /// <summary>Builds <paramref name="pdf"/> from its XML in <paramref name="samplesDirectory"/>.</summary>
    public static byte[] Build(SamplePdf pdf, string samplesDirectory)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        if (pdf.Xml is null || pdf.FileName is null || pdf.Profile is null)
        {
            return HybridPdf.Create([], null);
        }

        var invoice = File.ReadAllBytes(Path.Combine(samplesDirectory, pdf.Xml));

        return HybridPdf.Create([(pdf.FileName, invoice)], HybridPdf.Xmp(pdf.Profile, pdf.FileName));
    }
}

/// <summary>A sample PDF and what it is built from.</summary>
/// <param name="Path">The PDF, below <see cref="SamplePdfs.Directory"/>.</param>
/// <param name="Xml">The invoice it carries, below <see cref="SamplePdfs.Directory"/>; <see langword="null"/> for a PDF without one.</param>
/// <param name="FileName">The name it carries the invoice under.</param>
/// <param name="Profile">The profile its XMP metadata declares.</param>
public sealed record SamplePdf(string Path, string? Xml, string? FileName, string? Profile);
