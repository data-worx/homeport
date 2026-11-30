// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The rules of XRechnung Extension (BR-DEX-nn): attachments of the type
/// XML, sub invoice lines, third party payments and the codes XR01, XR02 and
/// XR03 as identification schemes.
/// </summary>
/// <remarks>
/// The schematron joins the lists of schemes with the codes of XRechnung
/// Extension, which leaves two spaces where they meet, so it finds a blank
/// scheme as well; <see cref="IsCodedInJoinedList"/> tests it so. The
/// sub invoice lines and third party payments exist in a UBL Invoice only,
/// BR-DEX-15 in CII only.
/// </remarks>
public static partial class XRechnungRules
{
    // The MIME codes of an attached document XRechnung Extension allows.
    private static readonly string[] ExtensionMimeCodes =
    [
        "application/pdf",
        "image/png",
        "image/jpeg",
        "text/csv",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.oasis.opendocument.spreadsheet",
        "application/xml",
    ];

    // The namespace of the UBL Invoice root element.
    private static readonly XNamespace UblInvoice = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";

    /// <summary>BR-DEX-01: an attached document (BT-125) carries a MIME code XRechnung Extension allows, <c>application/xml</c> included.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.Root.Descendants(input.IsCii ? Ram + "AttachmentBinaryObject" : Cbc + "EmbeddedDocumentBinaryObject")
            .Where(attachment => !ExtensionMimeCodes.Contains(attachment.Attribute("mimeCode")?.Value, StringComparer.Ordinal))
            .Select(_ => "$.additionalSupportingDocuments");
    }

    /// <summary>BR-DEX-02: the net amount (BT-131) of an invoice line or sub invoice line with sub invoice lines is the sum of theirs.</summary>
    /// <remarks>Checked once for the UBL Invoice: a single line or sub invoice line whose sum differs breaks it.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex02(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!IsUblInvoice(input))
        {
            return [];
        }

        var lines = input.Root.Elements(Cac + "InvoiceLine").Where(line => line.Elements(Cac + "SubInvoiceLine").Any());
        var subLines = input.Root.Descendants(Cac + "SubInvoiceLine").Where(line => line.Elements(Cac + "SubInvoiceLine").Any());

        return BrokenAt(!lines.Concat(subLines).All(SumsItsSubInvoiceLines), "$.lines");

        static bool SumsItsSubInvoiceLines(XElement line) => XPathNumbers.AreEqual(
            XPathNumbers.Decimal(line.Element(Cbc + "LineExtensionAmount")),
            XPathNumbers.Sum(line.Elements(Cac + "SubInvoiceLine").Elements(Cbc + "LineExtensionAmount")));
    }

    /// <summary>BR-DEX-03: every sub invoice line of the UBL Invoice carries exactly one VAT information (BG-DEX-06).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex03(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var broken = IsUblInvoice(input)
            && input.Root.Descendants(Cac + "SubInvoiceLine").Elements(Cac + "Item").Any(item => item.Elements(Cac + "ClassifiedTaxCategory").Count() != 1);

        return BrokenAt(broken, "$.lines");
    }

    /// <summary>BR-DEX-04: the scheme of a party identifier (BT-29, BT-46, BT-60) is a code of ISO 6523 ICD or XR01, XR02 or XR03.</summary>
    /// <remarks>
    /// UBL accepts the scheme <c>SEPA</c> as well below the seller or the
    /// payee. CII checks every global identifier with a scheme but those of
    /// a product and of a ship-to party.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex04(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var list = CodeLists.Named(CodeLists.Iso6523IcdXRechnungExtension);
        if (input.IsCii)
        {
            var identifiers = input.Root.Descendants(Ram + "GlobalID")
                .Where(identifier => identifier.Attribute(SchemeIdAttribute) is not null
                    && !identifier.Ancestors().Any(ancestor => ancestor.Name == Ram + "SpecifiedTradeProduct" || ancestor.Name == Ram + "ShipToTradeParty"));

            return SchemesNotCoded(input, identifiers, list);
        }

        return ChildrenWithScheme(input, Cac + "PartyIdentification", Cbc + "ID")
            .Where(identifier => !IsCodedInJoinedList(identifier.Attribute(SchemeIdAttribute)?.Value, list) && !IsSepaOfSellerOrPayee(identifier))
            .Select(identifier => CodeListRules.PartyPathOf(input, identifier));
    }

    /// <summary>BR-DEX-05: the scheme of a legal registration identifier (BT-30, BT-47, BT-61) is a code of ISO 6523 ICD or XR01, XR02 or XR03.</summary>
    /// <remarks>CII checks every <c>ram:ID</c> with a scheme outside a tax registration.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex05(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var identifiers = input.IsCii
            ? input.Root.Descendants(Ram + "ID").Where(identifier => identifier.Attribute(SchemeIdAttribute) is not null && !identifier.Ancestors(Ram + "SpecifiedTaxRegistration").Any())
            : ChildrenWithScheme(input, Cac + "PartyLegalEntity", Cbc + "CompanyID");

        return SchemesNotCoded(input, identifiers, CodeLists.Named(CodeLists.Iso6523IcdXRechnungExtension));
    }

    /// <summary>BR-DEX-06: the scheme of an item standard identifier (BT-157) is a code of ISO 6523 ICD or XR01, XR02 or XR03.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex06(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var identifiers = input.IsCii
            ? ChildrenWithScheme(input, Ram + "SpecifiedTradeProduct", Ram + "GlobalID")
            : ChildrenWithScheme(input, Cac + "StandardItemIdentification", Cbc + "ID");

        return identifiers
            .Where(identifier => !IsCodedInJoinedList(identifier.Attribute(SchemeIdAttribute)?.Value, CodeLists.Named(CodeLists.Iso6523IcdXRechnungExtension)))
            .Select(identifier => CodeListRules.LineOr(input, identifier, RulePaths.Invoice));
    }

    /// <summary>BR-DEX-07: the scheme of an electronic address (BT-34, BT-49) is a code of the EAS list or XR01, XR02 or XR03.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex07(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var addresses = input.IsCii
            ? ChildrenWithScheme(input, Ram + "URIUniversalCommunication", Ram + "URIID")
            : input.Root.Descendants(Cbc + "EndpointID").Where(address => address.Attribute(SchemeIdAttribute) is not null);

        return SchemesNotCoded(input, addresses, CodeLists.Named(CodeLists.EasXRechnungExtension));
    }

    /// <summary>BR-DEX-08: the scheme of the deliver to location identifier (BT-71) is a code of ISO 6523 ICD or XR01, XR02 or XR03.</summary>
    /// <remarks>UBL checks every delivery location's identifier with a scheme; CII the global identifiers of the ship-to party of the header.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex08(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var identifiers = input.IsCii
            ? ChildrenWithScheme(input, Ram + "ShipToTradeParty", Ram + "GlobalID").Where(identifier => identifier.Parent?.Parent?.Name == Ram + "ApplicableHeaderTradeDelivery")
            : ChildrenWithScheme(input, Cac + "DeliveryLocation", Cbc + "ID");

        return identifiers
            .Where(identifier => !IsCodedInJoinedList(identifier.Attribute(SchemeIdAttribute)?.Value, CodeLists.Named(CodeLists.Iso6523IcdXRechnungExtension)))
            .Select(identifier => CodeListRules.LineOr(input, identifier, "$.deliveryInformation"));
    }

    /// <summary>BR-DEX-09: the amount due for payment (BT-115) is the total with VAT (BT-112) less the paid amount (BT-113) plus the rounding amount (BT-114) plus the third party payments (BT-DEX-002).</summary>
    /// <remarks>
    /// It takes the place of BR-CO-16 in XRechnung Extension. UBL checks
    /// every monetary total, rounded to cents as the schematron rounds; a
    /// missing amount due or total with VAT breaks it.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex09(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            return [];
        }

        return input.Root.Descendants(Cac + "LegalMonetaryTotal")
            .Where(total => !HoldsBrDex09(total))
            .Select(_ => "$.documentTotals.amountDueForPayment");

        static bool HoldsBrDex09(XElement total)
        {
            var prepaid = total.Element(Cbc + "PrepaidAmount") is { } paid ? XPathNumbers.Decimal(paid) : 0m;
            var rounding = total.Element(Cbc + "PayableRoundingAmount") is { } round ? XPathNumbers.Decimal(round) : 0m;
            var thirdParty = total.Parent?.Elements(Cac + "PrepaidPayment").Elements(Cbc + "PaidAmount") ?? [];
            var thirdPartySum = thirdParty.Any(amount => !IsBlank(amount)) ? XPathNumbers.Sum(thirdParty) : 0m;

            var due = XPathNumbers.RoundToCents(XPathNumbers.Subtract(XPathNumbers.Decimal(total.Element(Cbc + "PayableAmount")), rounding));
            var expected = XPathNumbers.RoundToCents(XPathNumbers.Add(XPathNumbers.Subtract(XPathNumbers.Decimal(total.Element(Cbc + "TaxInclusiveAmount")), prepaid), thirdPartySum));

            return XPathNumbers.AreEqual(due, expected);
        }
    }

    /// <summary>BR-DEX-10: a third party payment (BG-DEX-09) of the UBL Invoice carries its type (BT-DEX-001).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex10(RuleInput input) => ThirdPartyPaymentsBreaking(input, payment => !AnyNotBlank(payment.Elements(Cbc + "ID")));

    /// <summary>BR-DEX-11: a third party payment (BG-DEX-09) of the UBL Invoice carries its amount (BT-DEX-002).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex11(RuleInput input) => ThirdPartyPaymentsBreaking(input, payment => !AnyNotBlank(payment.Elements(Cbc + "PaidAmount")));

    /// <summary>BR-DEX-12: a third party payment (BG-DEX-09) of the UBL Invoice carries its description (BT-DEX-003).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex12(RuleInput input) => ThirdPartyPaymentsBreaking(input, payment => !AnyNotBlank(payment.Elements(Cbc + "InstructionID")));

    /// <summary>BR-DEX-13: the amount of a third party payment (BT-DEX-002) carries at most two decimals.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex13(RuleInput input) =>
        ThirdPartyPaymentsBreaking(input, payment => XPathNumbers.FractionLength(payment.Element(Cbc + "PaidAmount")) > 2);

    /// <summary>BR-DEX-14: the amount of a third party payment (BT-DEX-002) is in the invoice currency (BT-5).</summary>
    /// <remarks>A payment without an amount breaks it as well, as the schematron tests it.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex14(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var currencies = input.Root.Elements(Cbc + "DocumentCurrencyCode").Select(code => code.Value).ToList();

        return ThirdPartyPaymentsBreaking(input, payment => !payment.Elements(Cbc + "PaidAmount").Attributes(CurrencyIdAttribute)
            .Any(currency => currencies.Contains(currency.Value, StringComparer.Ordinal)));
    }

    /// <summary>BR-DEX-15: a CII invoice uses no sub invoice lines, which XRechnung does not support.</summary>
    /// <remarks>Each invoice line breaks it once any line of the document names a parent line.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDex15(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii || !input.Root.Descendants(Ram + "ParentLineID").Any())
        {
            return [];
        }

        return input.Lines
            .Select((line, index) => (line, index))
            .Where(entry => entry.line.Element(Ram + "AssociatedDocumentLineDocument") is not null)
            .Select(entry => RulePaths.Line(entry.index));
    }

    /// <summary>Whether the value is a code of a list the schematron joins with the codes of XRechnung, a blank one included.</summary>
    /// <remarks>
    /// The test is <c>not(contains(normalize-space(v), ' ')) and
    /// contains($joined, concat(' ', normalize-space(v), ' '))</c>, and the
    /// joined list holds two spaces where its parts meet.
    /// </remarks>
    /// <param name="value">The value, if there is one.</param>
    /// <param name="list">The joined list.</param>
    internal static bool IsCodedInJoinedList(string? value, CodeList list)
    {
        ArgumentNullException.ThrowIfNull(list);

        var code = NormalizeSpace(value);

        return !code.Contains(' ', StringComparison.Ordinal) && (code.Length == 0 || list.Contains(code));
    }

    /// <summary>Whether the document is a UBL Invoice, the one root the schematron checks some extension rules on.</summary>
    private static bool IsUblInvoice(RuleInput input) => input.Root.Name == UblInvoice + "Invoice";

    /// <summary>The paths of the identifiers whose scheme <paramref name="list"/> does not hold.</summary>
    private static IEnumerable<string> SchemesNotCoded(RuleInput input, IEnumerable<XElement> identifiers, CodeList list) => identifiers
        .Where(identifier => !IsCodedInJoinedList(identifier.Attribute(SchemeIdAttribute)?.Value, list))
        .Select(identifier => CodeListRules.PartyPathOf(input, identifier));

    /// <summary>The elements named <paramref name="name"/> below a parent named <paramref name="parent"/> that carry a scheme.</summary>
    private static IEnumerable<XElement> ChildrenWithScheme(RuleInput input, XName parent, XName name) => input.Root.Descendants(name)
        .Where(element => element.Parent?.Name == parent && element.Attribute(SchemeIdAttribute) is not null);

    /// <summary>Whether a UBL party identifier has the scheme SEPA below the seller or the payee.</summary>
    private static bool IsSepaOfSellerOrPayee(XElement identifier) =>
        NormalizeSpace(identifier.Attribute(SchemeIdAttribute)?.Value) == SepaScheme
        && identifier.Ancestors().Any(ancestor => ancestor.Name == Cac + "AccountingSupplierParty" || ancestor.Name == Cac + "PayeeParty");

    /// <summary>The path of every third party payment of the UBL Invoice that <paramref name="breaks"/> the rule.</summary>
    private static IEnumerable<string> ThirdPartyPaymentsBreaking(RuleInput input, Func<XElement, bool> breaks)
    {
        ArgumentNullException.ThrowIfNull(input);

        return IsUblInvoice(input)
            ? input.Root.Elements(Cac + "PrepaidPayment").Where(breaks).Select(_ => RulePaths.Invoice)
            : [];
    }
}
