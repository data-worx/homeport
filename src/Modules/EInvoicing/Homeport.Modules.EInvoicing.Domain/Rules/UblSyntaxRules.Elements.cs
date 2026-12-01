// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The syntax-bound rules of UBL whose schematron context is an element other
/// than the root: an invoice line, a party, a payment means, an address, an
/// amount. A context without a leading <c>/</c> matches its element at any
/// level, a line's or a price's included, and so does each method.
/// </summary>
public static partial class UblSyntaxRules
{
    /// <summary>UBL-SR-06: a billing reference holds at most one preceding invoice reference (BG-3).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr06(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BillingReferences(input).Where(reference => reference.Elements(Cac + "InvoiceDocumentReference").Count() > 1)
            .Select(reference => CodeListRules.LineOr(input, reference, "$.precedingInvoiceReferences"));
    }

    /// <summary>UBL-SR-07: a billing reference holds a preceding invoice reference with its number (BT-25).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr07(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BillingReferences(input).Where(reference => !reference.Elements(Cac + "InvoiceDocumentReference").Elements(Cbc + "ID").Any())
            .Select(reference => CodeListRules.LineOr(input, reference, "$.precedingInvoiceReferences"));
    }

    /// <summary>UBL-SR-25: a deliver to party carries exactly one name (BT-70).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr25(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return AtAnyLevel(input, Cac + "Delivery")
            .Where(delivery => delivery.Elements(Cac + "DeliveryParty").Any()
                && delivery.Elements(Cac + "DeliveryParty").Elements(Cac + "PartyName").Elements(Cbc + "Name").Count() != 1)
            .Select(delivery => CodeListRules.LineOr(input, delivery, "$.deliveryInformation.deliverToPartyName"));
    }

    /// <summary>UBL-SR-32: a VAT breakdown carries at most one VAT exemption reason text (BT-120).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr32(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? []
            : RuleContexts.VatBreakdowns(input)
                .Where(context => context.Element.Elements(Cac + "TaxCategory").Elements(Cbc + "TaxExemptionReason").Count() > 1)
                .Select(context => context.PathTo("exemptionReason"));
    }

    /// <summary>UBL-SR-33: an additional document reference carries at most one document description.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr33(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return AtAnyLevel(input, Cac + "AdditionalDocumentReference")
            .Where(reference => reference.Elements(Cbc + "DocumentDescription").Count() > 1)
            .Select(ReferencePath);
    }

    /// <summary>
    /// UBL-SR-43: only the additional document reference of the invoiced
    /// object (BT-18), or of a credit note's project (BT-11), carries a
    /// document type code or a scheme of its identifier.
    /// </summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr43(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return AtAnyLevel(input, Cac + "AdditionalDocumentReference")
            .Where(reference => !(IsInvoicedObject(reference)
                || (input.IsCreditNote && reference.Elements(Cbc + "DocumentTypeCode").Any(code => code.Value == ProjectTypeCode))
                || (!reference.Elements(Cbc + "ID").Any(id => id.Attribute(SchemeIdAttribute) is not null) && reference.Element(Cbc + "DocumentTypeCode") is null)))
            .Select(ReferencePath);
    }

    /// <summary>UBL-SR-42: the seller carries at most two party tax schemes.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr42(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return AtAnyLevel(input, Cac + "Party")
            .Where(party => party.Parent?.Name == Cac + "AccountingSupplierParty" && party.Elements(Cac + "PartyTaxScheme").Count() > 2)
            .Select(_ => "$.seller");
    }

    /// <summary>UBL-SR-51: an address carries at most one address line, the third line (BT-162 and its likes).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr51(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? []
            : input.Root.Descendants()
                .Where(address => (address.Name == Cac + "PostalAddress" || address.Name == Cac + "Address") && address.Elements(Cac + "AddressLine").Count() > 1)
                .Select(address => CodeListRules.PartyPathOf(input, address));
    }

    /// <summary>UBL-SR-53: a party tax scheme that names its tax scheme carries a company identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr53(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return AtAnyLevel(input, Cac + "PartyTaxScheme")
            .Where(scheme => !(scheme.Elements(Cac + "TaxScheme").Elements(Cbc + "ID").Any() && scheme.Elements(Cbc + "CompanyID").Any()))
            .Select(scheme => CodeListRules.PartyPathOf(input, scheme));
    }

    /// <summary>UBL-SR-58: a financial institution branch carries exactly one payment service provider identifier (BT-86).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr58(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return InPaymentMeans(
            input,
            means => means.Elements(Cac + "PayeeFinancialAccount").Elements(Cac + "FinancialInstitutionBranch").ToList() is var branches
                && branches.Count > 0
                && branches.Elements(Cbc + "ID").Count() != 1,
            "creditTransfers");
    }

    /// <summary>UBL-DT-01: an amount has at most two fraction digits; the price amounts and the amounts of a price with an allowance are left out.</summary>
    /// <remarks>
    /// The schematron counts the characters after the first point of the
    /// value as it is written, so trailing zeros and trailing whitespace
    /// count as well.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblDt01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? []
            : input.Root.Descendants()
                .Where(element => element.Name.LocalName.EndsWith("Amount", StringComparison.Ordinal)
                    && !element.Name.LocalName.EndsWith("PriceAmount", StringComparison.Ordinal)
                    && !element.Ancestors(Cac + "Price").Elements(Cac + "AllowanceCharge").Any())
                .Where(amount => amount.Value.IndexOf('.', StringComparison.Ordinal) is var point and >= 0 && StringLength(amount.Value[(point + 1)..]) > 2)
                .Select(input.LinePathOf);
    }

    /// <summary>UBL-DT-06: a binary object carries its MIME code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblDt06(RuleInput input) => BinaryObjectsWithout(input, "mimeCode");

    /// <summary>UBL-DT-07: a binary object carries its file name.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblDt07(RuleInput input) => BinaryObjectsWithout(input, "filename");

    /// <summary>The elements named <paramref name="name"/> at any level; none for a CII invoice.</summary>
    private static IEnumerable<XElement> AtAnyLevel(RuleInput input, XName name) => input.IsCii ? [] : input.Root.Descendants(name);

    /// <summary>The billing references at any level.</summary>
    private static IEnumerable<XElement> BillingReferences(RuleInput input) => AtAnyLevel(input, Cac + "BillingReference");

    /// <summary>The path of an additional document reference: the invoiced object identifier or the supporting documents.</summary>
    private static string ReferencePath(XElement reference) =>
        IsInvoicedObject(reference) ? "$.invoicedObjectIdentifier" : "$.additionalSupportingDocuments";

    /// <summary>The paths of the binary objects without the attribute <paramref name="attribute"/>.</summary>
    private static IEnumerable<string> BinaryObjectsWithout(RuleInput input, string attribute)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? []
            : input.Root.Descendants()
                .Where(element => element.Name.LocalName.EndsWith("BinaryObject", StringComparison.Ordinal) && element.Attribute(attribute) is null)
                .Select(_ => "$.additionalSupportingDocuments");
    }

    /// <summary>The paths below every invoice line that breaks <paramref name="broken"/>, at its member <paramref name="member"/>.</summary>
    private static IEnumerable<string> InLines(RuleInput input, Func<XElement, bool> broken, string member) =>
        input.IsCii ? [] : LineElements(input).Where(broken).Select(line => $"{input.LinePathOf(line)}.{member}");

    /// <summary>The paths of every payment means that breaks <paramref name="broken"/>, at its member <paramref name="member"/> of the payment instructions.</summary>
    private static IEnumerable<string> InPaymentMeans(RuleInput input, Func<XElement, bool> broken, string member) =>
        AtAnyLevel(input, Cac + "PaymentMeans").Where(broken).Select(means => CodeListRules.LineOr(input, means, $"$.paymentInstructions.{member}"));

    /// <summary>The paths of every seller's tax representative that carries more than one element at <paramref name="parent"/>/<paramref name="child"/>.</summary>
    private static IEnumerable<string> InTaxRepresentatives(RuleInput input, XName parent, XName child, string path) =>
        AtAnyLevel(input, Cac + "TaxRepresentativeParty").Where(party => party.Elements(parent).Elements(child).Count() > 1).Select(_ => path);

    /// <summary>
    /// The paths of every payee that carries more than one of <paramref name="elements"/>,
    /// or whose name equals the seller's name in every comparison.
    /// </summary>
    /// <remarks>
    /// The schematron requires the payee's name to differ from the seller's,
    /// as a general comparison <c>!=</c> tests it, so a payee or a seller
    /// without a name breaks the rule as well.
    /// </remarks>
    private static IEnumerable<string> PayeeRule(RuleInput input, Func<XElement, IEnumerable<XElement>> elements, string path) =>
        AtAnyLevel(input, Cac + "PayeeParty")
            .Where(payee => !(elements(payee).Count() <= 1
                && AnyDiffers(
                    payee.Elements(Cac + "PartyName").Elements(Cbc + "Name"),
                    payee.Parent!.Elements(Cac + "AccountingSupplierParty").Elements(Cac + "Party").Elements(Cac + "PartyLegalEntity").Elements(Cbc + "RegistrationName"))))
            .Select(_ => path);

    /// <summary>The paths of every allowance or, with <paramref name="isCharge"/>, charge that carries more than one reason (BT-97, BT-104).</summary>
    private static IEnumerable<string> AllowanceOrChargeReasons(RuleInput input, bool isCharge) =>
        input.IsCii
            ? []
            : RuleContexts.AllowancesOrChargesAnywhere(input, isCharge)
                .Where(context => context.Element.Elements(Cbc + "AllowanceChargeReason").Count() > 1)
                .Select(context => context.PathTo("reason"));
}
