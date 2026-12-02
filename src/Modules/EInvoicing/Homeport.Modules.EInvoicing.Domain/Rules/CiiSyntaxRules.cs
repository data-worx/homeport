// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The syntax-bound rules of EN 16931 for CII — CII-SR-nnn and CII-DT-nnn —
/// as the EN 16931 validation artefacts test them, each of which returns the
/// JSON path of every place the invoice breaks it.
/// </summary>
/// <remarks>
/// The rules are checked in the document, since they concern the CII
/// elements rather than the semantic model, and return nothing for a UBL
/// invoice. The rules that forbid an element or an attribute, or that count
/// one, are a table, checked alike; every other rule is a method of its own,
/// following the context and the test of its schematron. Each rule reports
/// every distinct path it is broken at.
/// <para>
/// The schematron holds every rule in one pattern, so an element is checked
/// only by the first rule whose context matches it. The contexts below follow
/// that order: a context leaves out the elements an earlier one takes, and a
/// rule that an earlier one always shadows is never reported.
/// </para>
/// </remarks>
public static partial class CiiSyntaxRules
{
    /// <summary>A rule an earlier rule of the same pattern always shadows, so the schematron never reports it.</summary>
    private static readonly Func<RuleInput, IEnumerable<string>> Shadowed = _ => [];

    /// <summary>Every syntax-bound rule of CII, by its identifier.</summary>
    public static IReadOnlyDictionary<string, Func<RuleInput, IEnumerable<string>>> All { get; } =
        Structural.Concat(Tabled).ToDictionary(StringComparer.Ordinal);

    /// <summary>The root element, as the context <c>/rsm:CrossIndustryInvoice</c> selects it; none for a UBL invoice.</summary>
    private static IEnumerable<XElement> Root(RuleInput input) => input.IsCii ? [input.Root] : [];

    /// <summary>The document context, <c>/rsm:CrossIndustryInvoice/rsm:ExchangedDocumentContext</c>.</summary>
    private static IEnumerable<XElement> DocumentContext(RuleInput input) => Root(input).Elements(Rsm + "ExchangedDocumentContext");

    /// <summary>The document header, <c>/rsm:CrossIndustryInvoice/rsm:ExchangedDocument</c>.</summary>
    private static IEnumerable<XElement> Document(RuleInput input) => Root(input).Elements(Rsm + "ExchangedDocument");

    /// <summary>The notes of the document header.</summary>
    private static IEnumerable<XElement> DocumentNotes(RuleInput input) => Document(input).Elements(Ram + "IncludedNote");

    /// <summary>The trade transaction below the root.</summary>
    private static IEnumerable<XElement> Transaction(RuleInput input) => Root(input).Elements(Rsm + "SupplyChainTradeTransaction");

    /// <summary>The invoice lines.</summary>
    private static IEnumerable<XElement> LineItems(RuleInput input) => Transaction(input).Elements(Ram + "IncludedSupplyChainTradeLineItem");

    /// <summary>The line documents of the invoice lines.</summary>
    private static IEnumerable<XElement> LineDocuments(RuleInput input) => LineItems(input).Elements(Ram + "AssociatedDocumentLineDocument");

    /// <summary>The items of the invoice lines.</summary>
    private static IEnumerable<XElement> Products(RuleInput input) => LineItems(input).Elements(Ram + "SpecifiedTradeProduct");

    /// <summary>The item attributes of the invoice lines.</summary>
    private static IEnumerable<XElement> ProductCharacteristics(RuleInput input) => Products(input).Elements(Ram + "ApplicableProductCharacteristic");

    /// <summary>The trade agreements of the invoice lines.</summary>
    private static IEnumerable<XElement> LineAgreements(RuleInput input) => LineItems(input).Elements(Ram + "SpecifiedLineTradeAgreement");

    /// <summary>The trade deliveries of the invoice lines.</summary>
    private static IEnumerable<XElement> LineDeliveries(RuleInput input) => LineItems(input).Elements(Ram + "SpecifiedLineTradeDelivery");

    /// <summary>The trade settlements of the invoice lines.</summary>
    private static IEnumerable<XElement> LineSettlements(RuleInput input) => LineItems(input).Elements(Ram + "SpecifiedLineTradeSettlement");

    /// <summary>The VAT category codes of the invoice lines.</summary>
    private static IEnumerable<XElement> LineTaxCategoryCodes(RuleInput input) =>
        LineSettlements(input).Elements(Ram + "ApplicableTradeTax").Elements(Ram + "CategoryCode");

    /// <summary>The header trade agreement.</summary>
    private static IEnumerable<XElement> HeaderAgreements(RuleInput input) => Transaction(input).Elements(Ram + "ApplicableHeaderTradeAgreement");

    /// <summary>The additional referenced documents of the header trade agreement.</summary>
    private static IEnumerable<XElement> HeaderAdditionalDocuments(RuleInput input) => HeaderAgreements(input).Elements(Ram + "AdditionalReferencedDocument");

    /// <summary>The attached documents of the header's additional referenced documents.</summary>
    private static IEnumerable<XElement> HeaderAttachments(RuleInput input) => HeaderAdditionalDocuments(input).Elements(Ram + "AttachmentBinaryObject");

    /// <summary>The header trade delivery.</summary>
    private static IEnumerable<XElement> HeaderDeliveries(RuleInput input) => Transaction(input).Elements(Ram + "ApplicableHeaderTradeDelivery");

    /// <summary>The header trade settlement.</summary>
    private static IEnumerable<XElement> HeaderSettlements(RuleInput input) => Transaction(input).Elements(Ram + "ApplicableHeaderTradeSettlement");

    /// <summary>The document totals.</summary>
    private static IEnumerable<XElement> HeaderSummations(RuleInput input) =>
        HeaderSettlements(input).Elements(Ram + "SpecifiedTradeSettlementHeaderMonetarySummation");

    /// <summary>The payment means at any level.</summary>
    private static IEnumerable<XElement> PaymentMeans(RuleInput input) => Root(input).Descendants(Ram + "SpecifiedTradeSettlementPaymentMeans");

    /// <summary>The allowances and charges at any level.</summary>
    private static IEnumerable<XElement> AllowanceCharges(RuleInput input) => Root(input).Descendants(Ram + "SpecifiedTradeAllowanceCharge");

    /// <summary>The allowances and charges of gross prices at any level.</summary>
    private static IEnumerable<XElement> PriceAllowances(RuleInput input) =>
        Root(input).Descendants(Ram + "GrossPriceProductTradePrice").Elements(Ram + "AppliedTradeAllowanceCharge");

    /// <summary>The elements of any namespace whose name ends in <c>DocumentContextParameter</c>.</summary>
    private static IEnumerable<XElement> DocumentContextParameters(RuleInput input) =>
        Root(input).Descendants().Where(element => element.Name.LocalName.EndsWith("DocumentContextParameter", StringComparison.Ordinal));

    /// <summary>
    /// The specification identifier, the invoice number, the invoice line
    /// identifiers and the item sellers' identifiers, the union one context
    /// of the schematron names.
    /// </summary>
    private static IEnumerable<XElement> NamedIdentifiers(RuleInput input) =>
        DocumentContext(input).Elements(Ram + "GuidelineSpecifiedDocumentContextParameter").Elements(Ram + "ID")
            .Concat(Document(input).Elements(Ram + "ID"))
            .Concat(LineDocuments(input).Elements(Ram + "LineID"))
            .Concat(Products(input).Elements(Ram + "SellerAssignedID"));

    /// <summary>The CII elements whose name ends in <c>ID</c>, but those <see cref="NamedIdentifiers"/> takes.</summary>
    private static IEnumerable<XElement> Identifiers(RuleInput input) => RamEndingIn(input, "ID").Except(NamedIdentifiers(input));

    /// <summary>The type codes at any level.</summary>
    private static IEnumerable<XElement> TypeCodes(RuleInput input) => Root(input).Descendants(Ram + "TypeCode");

    /// <summary>The CII elements whose name ends in <c>ReferencedDocument</c>, but the header's additional referenced documents, which an earlier context takes.</summary>
    private static IEnumerable<XElement> ReferencedDocuments(RuleInput input) =>
        RamEndingIn(input, "ReferencedDocument").Except(HeaderAdditionalDocuments(input));

    /// <summary>The CII elements whose name ends in <c>Amount</c>, but the VAT total amount.</summary>
    private static IEnumerable<XElement> Amounts(RuleInput input) =>
        RamEndingIn(input, "Amount").Where(element => element.Name != Ram + "TaxTotalAmount");

    /// <summary>The CII elements whose name ends in <c>Quantity</c>.</summary>
    private static IEnumerable<XElement> Quantities(RuleInput input) => RamEndingIn(input, "Quantity");

    /// <summary>The CII elements whose name ends in <c>TradeTax</c>.</summary>
    private static IEnumerable<XElement> TradeTaxes(RuleInput input) => RamEndingIn(input, "TradeTax");

    /// <summary>The billing periods at any level.</summary>
    private static IEnumerable<XElement> BillingPeriods(RuleInput input) => Root(input).Descendants(Ram + "BillingSpecifiedPeriod");

    /// <summary>The postal addresses at any level.</summary>
    private static IEnumerable<XElement> PostalAddresses(RuleInput input) => Root(input).Descendants(Ram + "PostalTradeAddress");

    /// <summary>The dates of format 102 at any level.</summary>
    private static IEnumerable<XElement> Dates102(RuleInput input) =>
        Root(input).Descendants(Udt + "DateTimeString").Where(date => date.Attribute(FormatAttribute)?.Value == DateFormat102);

    /// <summary>The CII elements at any level whose local name ends in <paramref name="suffix"/>, as <c>//ram:*[ends-with(name(), '…')]</c> selects them.</summary>
    private static IEnumerable<XElement> RamEndingIn(RuleInput input, string suffix) =>
        Root(input).Descendants().Where(element => element.Name.Namespace == Ram && element.Name.LocalName.EndsWith(suffix, StringComparison.Ordinal));

    /// <summary>A rule broken where an element of the context carries an element at <paramref name="path"/>.</summary>
    private static Func<RuleInput, IEnumerable<string>> Absent(Func<RuleInput, IEnumerable<XElement>> context, params XName[] path) =>
        input => Breaches(input, context, element => Follow(element, path).FirstOrDefault());

    /// <summary>A rule broken where an element of the context, or one at <paramref name="path"/> below it, carries the attribute <paramref name="attribute"/>.</summary>
    private static Func<RuleInput, IEnumerable<string>> AttributeAbsent(Func<RuleInput, IEnumerable<XElement>> context, string attribute, params XName[] path) =>
        input => Breaches(input, context, element => Follow(element, path).FirstOrDefault(found => found.Attribute(attribute) is not null));

    /// <summary>A rule broken where an element of the context carries more than one element at <paramref name="path"/>; it points at the second.</summary>
    private static Func<RuleInput, IEnumerable<string>> AtMostOnce(Func<RuleInput, IEnumerable<XElement>> context, params XName[] path) =>
        input => Breaches(input, context, element => Follow(element, path).Skip(1).FirstOrDefault());

    /// <summary>A rule broken where an element of the context carries no element at <paramref name="path"/>, or more than one; it points at the second, or at the context.</summary>
    private static Func<RuleInput, IEnumerable<string>> ExactlyOnce(Func<RuleInput, IEnumerable<XElement>> context, params XName[] path) =>
        input => Breaches(input, context, element => Follow(element, path).Take(2).ToList() switch
        {
            [_] => null,
            [_, var second] => second,
            _ => element,
        });

    /// <summary>The distinct paths of the elements <paramref name="breach"/> finds in the elements of the context; none for a UBL invoice.</summary>
    private static IEnumerable<string> Breaches(RuleInput input, Func<RuleInput, IEnumerable<XElement>> context, Func<XElement, XElement?> breach) =>
        PathsOf(input, context(input).Select(breach).OfType<XElement>());

    /// <summary>The distinct paths of the party, the invoice line or the invoice each element belongs to.</summary>
    private static IEnumerable<string> PathsOf(RuleInput input, IEnumerable<XElement> elements) =>
        elements.Select(element => CodeListRules.PartyPathOf(input, element)).Distinct(StringComparer.Ordinal);

    /// <summary><paramref name="path"/> once when any element is broken, else none.</summary>
    private static IEnumerable<string> At(IEnumerable<XElement> broken, string path) => broken.Any() ? [path] : [];

    /// <summary>The elements reached from <paramref name="from"/> through the children named by <paramref name="path"/>; the element itself for no path.</summary>
    private static IEnumerable<XElement> Follow(XElement from, IEnumerable<XName> path) =>
        path.Aggregate<XName, IEnumerable<XElement>>([from], (elements, name) => elements.Elements(name));
}
