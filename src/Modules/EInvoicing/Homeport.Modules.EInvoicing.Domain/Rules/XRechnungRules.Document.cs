// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>The rules of XRechnung on the invoice as a whole: its type, references, payment terms, attachments, VAT breakdown and dates.</summary>
/// <remarks>
/// The regular expressions are those of the schematron, written for .NET
/// with XPath's meaning: <c>\s</c> is one of the four characters XPath
/// counts as whitespace, <c>.</c> is any character but a line break,
/// <c>^</c> and <c>$</c> are the start and end of the whole value.
/// </remarks>
public static partial class XRechnungRules
{
    // The VAT category codes (UNCL 5305) BR-DE-16 asks a seller's tax identifier for.
    private static readonly string[] TaxedCategories = ["S", "Z", "E", "AE", "K", "G", "L", "M"];

    // The invoice type codes (UNTDID 1001) BR-DE-17 expects.
    private static readonly string[] ExpectedTypeCodes = ["326", "380", "384", "389", "381", "875", "876", "877"];

    // The invoice type code of a corrected invoice.
    private const string CorrectedInvoice = "384";

    // The document type code (UNTDID 1001) of an additional supporting document in CII.
    private const string SupportingDocumentType = "916";

    // The format of a CII date the rules allow, CCYYMMDD.
    private const string DateFormat = "102";

    // $XR-SKONTO-REGEX: one line of cash discount terms.
    private static readonly Regex SkontoLine = new(@"(\A|\r?\n)#(SKONTO)#TAGE=([0-9]+#PROZENT=[0-9]+\.[0-9]{2})(#BASISBETRAG=-?[0-9]+\.[0-9]{2})?#\z", RegexOptions.CultureInvariant);

    // tokenize(., '(\r?\n)'): the lines of a value.
    private static readonly Regex LineBreak = new(@"\r?\n", RegexOptions.CultureInvariant);

    // tokenize(., '#.+#'): a segment between the first and the last # of a line.
    private static readonly Regex SkontoSegment = new(@"#[^\n\r]+#", RegexOptions.CultureInvariant);

    // '^\s*\n': what follows the last cash discount line starts with a line break.
    private static readonly Regex StartsWithLineBreak = new(@"\A[ \t\n\r]*\n", RegexOptions.CultureInvariant);

    // $XR-URL-REGEX: an absolute URL with a scheme.
    private static readonly Regex AbsoluteUrl = new(@"\A[a-zA-Z][a-zA-Z0-9+.-]+:", RegexOptions.CultureInvariant);

    // '^\d{4}-\d{2}-\d{2}$': a UBL date without a timezone.
    private static readonly Regex UblDate = new(@"\A\d{4}-\d{2}-\d{2}\z", RegexOptions.CultureInvariant);

    // '^\d{8}$': a CII date in format 102.
    private static readonly Regex CiiDate = new(@"\A\d{8}\z", RegexOptions.CultureInvariant);

    // The UBL dates BR-TMP-6 checks, wherever they occur.
    private static readonly string[] UblDateElements = ["IssueDate", "DueDate", "StartDate", "EndDate", "ActualDeliveryDate", "TaxPointDate", "PaymentDueDate"];

    // The namespace of CII's qualified data types.
    private static readonly XNamespace Qdt = "urn:un:unece:uncefact:data:standard:QualifiedDataType:100";

    /// <summary>BR-DE-1: the invoice carries payment instructions (BG-16).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe1(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var means = input.IsCii
            ? HeaderSettlement(input)?.Elements(Ram + "SpecifiedTradeSettlementPaymentMeans") ?? []
            : input.Root.Elements(Cac + "PaymentMeans");

        return BrokenAt(!means.Any(), PaymentInstructionsPath);
    }

    /// <summary>BR-DE-14: every VAT breakdown carries a VAT category rate (BT-119).</summary>
    /// <remarks>UBL checks the subtotals of the invoice's tax totals, CII the trade taxes of the header.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe14(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var breakdowns = input.IsCii
            ? (HeaderSettlement(input)?.Elements(Ram + "ApplicableTradeTax") ?? []).ToList()
            : input.Root.Elements(Cac + "TaxTotal").Elements(Cac + "TaxSubtotal").ToList();

        return breakdowns
            .Select((breakdown, index) => (breakdown, index))
            .Where(entry => !AnyNotBlank(input.IsCii
                ? entry.breakdown.Elements(Ram + "RateApplicablePercent")
                : entry.breakdown.Elements(Cac + "TaxCategory").Elements(Cbc + "Percent")))
            .Select(entry => $"{RulePaths.Item("$.vatBreakdowns", entry.index)}.rate");
    }

    /// <summary>BR-DE-15: the invoice carries a buyer reference (BT-10).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe15(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var references = input.IsCii
            ? HeaderAgreement(input)?.Elements(Ram + "BuyerReference") ?? []
            : input.Root.Elements(Cbc + "BuyerReference");

        return BrokenAt(!AnyNotBlank(references), "$.buyerReference");
    }

    /// <summary>BR-DE-16: an invoice with a taxed VAT category names the seller's VAT identifier (BT-31), tax registration identifier (BT-32) or tax representative (BG-11).</summary>
    /// <remarks>
    /// The categories are S, Z, E, AE, K, G, L and M, compared exactly. UBL
    /// looks at the document level allowances and charges, as their
    /// indicator reads exactly <c>false</c> or <c>true</c>, and at the
    /// lines; any company identifier of the seller's tax schemes counts.
    /// CII asks of the lines' trade taxes whether any is of the type VAT
    /// and any of a taxed category, not necessarily the same one, and of a
    /// document level allowance or charge whether its trade tax as a whole
    /// reads <c>VAT</c>; only a tax registration of the scheme VA or FC
    /// counts.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe16(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(input.IsCii ? BrokenInCii(input) : BrokenInUbl(input), "$.seller.vatIdentifier");

        static bool BrokenInUbl(RuleInput input)
        {
            var documentLevel = input.Root.Elements(Cac + "AllowanceCharge")
                .Where(entry => entry.Elements(Cbc + "ChargeIndicator").Any(indicator => indicator.Value is "false" or "true"))
                .Elements(Cac + "TaxCategory").Elements(Cbc + "ID");
            var lines = input.Lines.Elements(Cac + "Item").Elements(Cac + "ClassifiedTaxCategory").Elements(Cbc + "ID");
            if (!documentLevel.Concat(lines).Any(code => IsOneOf(code, TaxedCategories)))
            {
                return false;
            }

            var seller = input.Root.Elements(Cac + "AccountingSupplierParty").Elements(Cac + "Party");

            return !input.Root.Elements(Cac + "TaxRepresentativeParty").Any()
                && !AnyNotBlank(seller.Elements(Cac + "PartyTaxScheme").Elements(Cbc + "CompanyID"));
        }

        static bool BrokenInCii(RuleInput input)
        {
            var lineTaxes = Path(Transaction(input), Ram, "IncludedSupplyChainTradeLineItem", "SpecifiedLineTradeSettlement", "ApplicableTradeTax").ToList();
            var headerTaxes = Path(HeaderSettlement(input), Ram, "SpecifiedTradeAllowanceCharge", "CategoryTradeTax").ToList();
            var taxed = (lineTaxes.Elements(Ram + "TypeCode").Any(code => code.Value == VatScheme)
                    && lineTaxes.Elements(Ram + "CategoryCode").Any(code => IsOneOf(code, TaxedCategories)))
                || (headerTaxes.Any(tax => tax.Value == VatScheme)
                    && headerTaxes.Elements(Ram + "CategoryCode").Any(code => IsOneOf(code, TaxedCategories)));
            if (!taxed)
            {
                return false;
            }

            var agreement = HeaderAgreement(input);
            var registrations = Path(agreement, Ram, "SellerTradeParty", "SpecifiedTaxRegistration", "ID")
                .Where(identifier => NormalizeSpace(identifier.Attribute(SchemeIdAttribute)?.Value) is CiiVatRegistrationScheme or "FC");

            return !AnyNotBlank(registrations) && agreement?.Element(Ram + "SellerTaxRepresentativeTradeParty") is null;
        }
    }

    /// <summary>BR-DE-17: the invoice type code (BT-3) is one of 326, 380, 384, 389, 381, 875, 876 and 877.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe17(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!TypeCodesOf(input).Any(code => ExpectedTypeCodes.Contains(code, StringComparer.Ordinal)), "$.typeCode");
    }

    /// <summary>BR-DE-18: every line of the payment terms (BT-20) that starts with <c>#</c> is a cash discount line, and a line break follows the last one.</summary>
    /// <remarks>
    /// The schematron reads the first note of each payment terms. A line,
    /// its whitespace normalised, that starts with <c>#</c> must read
    /// <c>#SKONTO#TAGE=n#PROZENT=n.nn#</c>, optionally with
    /// <c>BASISBETRAG=n.nn#</c>; what follows the last segment between two
    /// <c>#</c> of all those notes must start with a line break. Without
    /// such a line, nothing is checked.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe18(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var notes = (input.IsCii
                ? Path(HeaderSettlement(input), Ram, "SpecifiedTradePaymentTerms").Select(terms => terms.Element(Ram + "Description"))
                : input.Root.Elements(Cac + "PaymentTerms").Select(terms => terms.Element(Cbc + "Note")))
            .OfType<XElement>()
            .Select(note => note.Value)
            .ToList();
        var discountLines = notes.SelectMany(note => Tokenize(note, LineBreak))
            .Select(NormalizeSpace)
            .Where(line => line.StartsWith('#'))
            .ToList();
        var rest = notes.SelectMany(note => Tokenize(note, SkontoSegment)).LastOrDefault();
        var broken = discountLines.Any(line => !SkontoLine.IsMatch(line))
            || (discountLines.Count > 0 && !StartsWithLineBreak.IsMatch(rest ?? string.Empty));

        return BrokenAt(broken, "$.paymentTerms");
    }

    /// <summary>BR-DE-21: the specification identifier (BT-24) is that of XRechnung 3.0, of its extension or of XRechnung CVD.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe21(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string[] identifiers = [CiusId, ExtensionId, CvdId];
        if (input.IsCii)
        {
            return input.Root.Elements(Rsm + "ExchangedDocumentContext")
                .Where(context => !context.Elements(Ram + "GuidelineSpecifiedDocumentContextParameter").Elements(Ram + "ID").Any(id => IsOneOf(id, identifiers)))
                .Select(_ => "$.processControl.specificationIdentifier");
        }

        return BrokenAt(!input.Root.Elements(Cbc + "CustomizationID").Any(id => IsOneOf(id, identifiers)), "$.processControl.specificationIdentifier");
    }

    /// <summary>BR-DE-22: the file names of the attached documents (BT-125) are unique.</summary>
    /// <remarks>
    /// A supporting document breaks it when its file name equals that of a
    /// supporting document before it below the same parent. UBL checks the
    /// invoice's own, CII every additional referenced document.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe22(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var documents = input.IsCii
            ? input.Root.Descendants(Ram + "AdditionalReferencedDocument")
            : input.Root.Elements(Cac + "AdditionalDocumentReference");
        var broken = documents.Any(document => FileNamesOf(input, document)
            .Intersect(document.ElementsBeforeSelf(document.Name).SelectMany(before => FileNamesOf(input, before)), StringComparer.Ordinal)
            .Any());

        return BrokenAt(broken, "$.additionalSupportingDocuments");
    }

    /// <summary>BR-DE-26: a corrected invoice (type code 384) names a preceding invoice (BG-3).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe26(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var corrected = input.IsCii
            ? NormalizedFirst(input.Root.Elements(Rsm + "ExchangedDocument").Elements(Ram + "TypeCode")) == CorrectedInvoice
            : TypeCodesOf(input).Contains(CorrectedInvoice, StringComparer.Ordinal);
        var referenced = input.IsCii
            ? HeaderSettlement(input)?.Element(Ram + "InvoiceReferencedDocument") is not null
            : input.Root.Elements(Cac + "BillingReference").Elements(Cac + "InvoiceDocumentReference").Any();

        return BrokenAt(corrected && !referenced, "$.precedingInvoiceReferences");
    }

    /// <summary>BR-DE-TMP-32: the invoice names the delivery date (BT-72), an invoicing period (BG-14) or a period in every invoice line (BG-26).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeTmp32(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            var transaction = Transaction(input);
            if (transaction is null)
            {
                return [];
            }

            var dated = Path(transaction, Ram, "ApplicableHeaderTradeDelivery", "ActualDeliverySupplyChainEvent", "OccurrenceDateTime").Any()
                || Path(transaction, Ram, "ApplicableHeaderTradeSettlement", "BillingSpecifiedPeriod").Any()
                || input.Lines.All(line => Path(line, Ram, "SpecifiedLineTradeSettlement", "BillingSpecifiedPeriod").Any());

            return BrokenAt(!dated, "$.deliveryInformation.actualDeliveryDate");
        }

        var ublDated = input.Root.Elements(Cac + "Delivery").Elements(Cbc + "ActualDeliveryDate").Any()
            || input.Root.Elements(Cac + "InvoicePeriod").Any()
            || input.Lines.All(line => line.Elements(Cac + "InvoicePeriod").Any());

        return BrokenAt(!ublDated, "$.deliveryInformation.actualDeliveryDate");
    }

    /// <summary>BR-TMP-2: the external document location (BT-124) is an absolute URL with a scheme.</summary>
    /// <remarks>
    /// UBL checks every external reference of the invoice's supporting
    /// documents, one without a URI included. CII checks the URI of a
    /// supporting document of the type 916, compared exactly, where it has one.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp2(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const string path = "$.additionalSupportingDocuments";
        if (input.IsCii)
        {
            return CiiSupportingDocuments(input)
                .Where(document => document.Element(Ram + "URIID") is { } uri && !AbsoluteUrl.IsMatch(uri.Value))
                .Select(_ => path);
        }

        return input.Root.Elements(Cac + "AdditionalDocumentReference").Elements(Cac + "Attachment").Elements(Cac + "ExternalReference")
            .Where(reference => !AbsoluteUrl.IsMatch(reference.Element(Cbc + "URI")?.Value ?? string.Empty))
            .Select(_ => path);
    }

    /// <summary>BR-TMP-3: where both the gross and the net price of a CII invoice line carry an item price base quantity (BT-149), they are equal, and so are their units (BT-150) where both carry one.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp3(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return [];
        }

        return input.Lines
            .Select((line, index) => (line, index))
            .Where(entry => BreaksBrTmp3(entry.line))
            .Select(entry => $"{RulePaths.Line(entry.index)}.priceDetails.baseQuantity");

        static bool BreaksBrTmp3(XElement line)
        {
            var gross = Path(line, Ram, "SpecifiedLineTradeAgreement", "GrossPriceProductTradePrice", "BasisQuantity").ToList();
            var net = Path(line, Ram, "SpecifiedLineTradeAgreement", "NetPriceProductTradePrice", "BasisQuantity").ToList();
            if (gross.Count == 0 || net.Count == 0)
            {
                return false;
            }

            var grossUnits = gross.Attributes(UnitCodeAttribute).Select(unit => unit.Value).ToList();
            var netUnits = net.Attributes(UnitCodeAttribute).Select(unit => unit.Value).ToList();
            var sameQuantity = gross.Any(quantity => net.Any(other => other.Value == quantity.Value));
            var sameUnit = netUnits.Count == 0 || grossUnits.Count == 0 || grossUnits.Intersect(netUnits, StringComparer.Ordinal).Any();

            return !(sameQuantity && sameUnit);
        }
    }

    /// <summary>BR-TMP-4: a CII supporting document of the type 916 carries at most one description (BT-123).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp4(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? CiiSupportingDocuments(input).Where(document => document.Elements(Ram + "Name").Count() > 1).Select(_ => "$.additionalSupportingDocuments")
            : [];
    }

    /// <summary>BR-TMP-5: a CII supporting document of the type 916 carries at most one attached document (BT-125).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp5(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? CiiSupportingDocuments(input).Where(document => document.Elements(Ram + "AttachmentBinaryObject").Count() > 1).Select(_ => "$.additionalSupportingDocuments")
            : [];
    }

    /// <summary>BR-TMP-6: every date of a UBL document reads <c>YYYY-MM-DD</c>, without a timezone.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp6(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            return [];
        }

        return input.Root.Descendants()
            .Where(element => element.Name.Namespace == Cbc && UblDateElements.Contains(element.Name.LocalName, StringComparer.Ordinal))
            .Where(date => !UblDate.IsMatch(NormalizeSpace(TextOf(date))))
            .Select(input.LinePathOf);
    }

    /// <summary>BR-TMP-7: every date of a CII document carries the format 102 and reads <c>YYYYMMDD</c>.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmp7(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return [];
        }

        return input.Root.Descendants()
            .Where(element => element.Name == Udt + "DateTimeString" || element.Name == Qdt + "DateTimeString" || element.Name == Udt + "DateString")
            .Where(date => NormalizeSpace(date.Attribute(FormatAttribute)?.Value) != DateFormat || !CiiDate.IsMatch(NormalizeSpace(TextOf(date))))
            .Select(input.LinePathOf);
    }

    /// <summary>The invoice type codes of the document, each with its whitespace normalised.</summary>
    private static IEnumerable<string> TypeCodesOf(RuleInput input) => input.IsCii
        ? input.Root.Elements(Rsm + "ExchangedDocument").Elements(Ram + "TypeCode").Select(code => NormalizeSpace(code.Value))
        : input.Root.Elements(Cbc + "InvoiceTypeCode").Concat(input.Root.Elements(Cbc + "CreditNoteTypeCode")).Select(code => NormalizeSpace(code.Value));

    /// <summary>The file names of the attached documents of a supporting document.</summary>
    private static IEnumerable<string> FileNamesOf(RuleInput input, XElement document) => (input.IsCii
            ? document.Elements(Ram + "AttachmentBinaryObject")
            : document.Elements(Cac + "Attachment").Elements(Cbc + "EmbeddedDocumentBinaryObject"))
        .Attributes("filename")
        .Select(name => name.Value);

    /// <summary>The CII supporting documents of the header agreement whose type code is exactly 916.</summary>
    private static IEnumerable<XElement> CiiSupportingDocuments(RuleInput input) =>
        (HeaderAgreement(input)?.Elements(Ram + "AdditionalReferencedDocument") ?? [])
            .Where(document => document.Elements(Ram + "TypeCode").Any(code => code.Value == SupportingDocumentType));

    /// <summary>The text an element holds directly, as <c>text()</c> selects it.</summary>
    private static string TextOf(XElement element) => string.Concat(element.Nodes().OfType<XText>().Select(text => text.Value));

    /// <summary>The parts of <paramref name="value"/> between the matches of <paramref name="separator"/>, as XPath's <c>tokenize</c> returns them: none for an empty value.</summary>
    private static IEnumerable<string> Tokenize(string value, Regex separator) => value.Length == 0 ? [] : separator.Split(value);
}
