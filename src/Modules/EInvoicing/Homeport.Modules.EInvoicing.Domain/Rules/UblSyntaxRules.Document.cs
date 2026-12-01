// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>The syntax-bound rules of UBL whose schematron context is the root element: how often an element occurs in the invoice.</summary>
public static partial class UblSyntaxRules
{
    /// <summary>UNTDID 1001: the type code of an additional document reference that holds the invoiced object identifier (BT-18).</summary>
    private const string InvoicedObjectTypeCode = "130";

    /// <summary>UNTDID 1001: the type code of an additional document reference that holds a credit note's project reference (BT-11).</summary>
    private const string ProjectTypeCode = "50";

    /// <summary>The scheme of a party identifier that holds the bank assigned creditor identifier (BT-90).</summary>
    private const string SepaScheme = "SEPA";

    /// <summary>The steps from the root to the seller's party.</summary>
    private static readonly XName[] SellerParty = [Cac + "AccountingSupplierParty", Cac + "Party"];

    /// <summary>The steps from the root to the buyer's party.</summary>
    private static readonly XName[] BuyerParty = [Cac + "AccountingCustomerParty", Cac + "Party"];

    /// <summary>Every rule of UBL that is not a forbidden path, by its identifier.</summary>
    private static Dictionary<string, Func<RuleInput, IEnumerable<string>>> Structural => new(StringComparer.Ordinal)
    {
        ["UBL-CR-002"] = UblCr002,
        ["UBL-CR-412"] = UblCr412,
        ["UBL-CR-665"] = UblCr665,
        ["UBL-CR-666"] = UblCr666,
        ["UBL-CR-673"] = UblCr673,
        ["UBL-DT-01"] = UblDt01,
        ["UBL-DT-06"] = UblDt06,
        ["UBL-DT-07"] = UblDt07,
        ["UBL-DT-18"] = UblDt18,
        ["UBL-SR-01"] = input => AtMostOnce(input, "$.contractReference", Cac + "ContractDocumentReference", Cbc + "ID"),
        ["UBL-SR-02"] = input => AtMostOnce(input, "$.receivingAdviceReference", Cac + "ReceiptDocumentReference", Cbc + "ID"),
        ["UBL-SR-03"] = input => AtMostOnce(input, "$.despatchAdviceReference", Cac + "DespatchDocumentReference", Cbc + "ID"),
        ["UBL-SR-04"] = UblSr04,
        ["UBL-SR-05"] = input => AtMostOnce(input, "$.paymentTerms", Cac + "PaymentTerms", Cbc + "Note"),
        ["UBL-SR-06"] = UblSr06,
        ["UBL-SR-07"] = UblSr07,
        ["UBL-SR-08"] = input => AtMostOnce(input, "$.invoicingPeriod", Cac + "InvoicePeriod"),
        ["UBL-SR-09"] = input => AtMostOnce(input, "$.seller.name", [.. SellerParty, Cac + "PartyLegalEntity", Cbc + "RegistrationName"]),
        ["UBL-SR-10"] = input => AtMostOnce(input, "$.seller.tradingName", [.. SellerParty, Cac + "PartyName", Cbc + "Name"]),
        ["UBL-SR-11"] = input => AtMostOnce(input, "$.seller.legalRegistrationIdentifier", [.. SellerParty, Cac + "PartyLegalEntity", Cbc + "CompanyID"]),
        ["UBL-SR-12"] = input => SellerTaxCompanyIds(input, isVat: true, "$.seller.vatIdentifier"),
        ["UBL-SR-13"] = input => SellerTaxCompanyIds(input, isVat: false, "$.seller.taxRegistrationIdentifier"),
        ["UBL-SR-14"] = input => AtMostOnce(input, "$.seller.additionalLegalInformation", [.. SellerParty, Cac + "PartyLegalEntity", Cbc + "CompanyLegalForm"]),
        ["UBL-SR-15"] = input => AtMostOnce(input, "$.buyer.name", [.. BuyerParty, Cac + "PartyLegalEntity", Cbc + "RegistrationName"]),
        ["UBL-SR-16"] = input => AtMostOnce(input, "$.buyer.identifier", [.. BuyerParty, Cac + "PartyIdentification", Cbc + "ID"]),
        ["UBL-SR-17"] = input => AtMostOnce(input, "$.buyer.legalRegistrationIdentifier", [.. BuyerParty, Cac + "PartyLegalEntity", Cbc + "CompanyID"]),
        ["UBL-SR-18"] = UblSr18,
        ["UBL-SR-19"] = input => PayeeRule(input, payee => payee.Elements(Cac + "PartyName").Elements(Cbc + "Name"), "$.payee.name"),
        ["UBL-SR-20"] = input => PayeeRule(
            input,
            payee => payee.Elements(Cac + "PartyIdentification").Elements(Cbc + "ID").Where(id => UpperCase(id.Attribute(SchemeIdAttribute)) != SepaScheme),
            "$.payee.identifier"),
        ["UBL-SR-21"] = input => PayeeRule(input, payee => payee.Elements(Cac + "PartyLegalEntity").Elements(Cbc + "CompanyID"), "$.payee.legalRegistrationIdentifier"),
        ["UBL-SR-22"] = input => InTaxRepresentatives(input, Cac + "PartyName", Cbc + "Name", "$.sellerTaxRepresentative.name"),
        ["UBL-SR-23"] = input => InTaxRepresentatives(input, Cac + "PartyTaxScheme", Cbc + "CompanyID", "$.sellerTaxRepresentative.vatIdentifier"),
        ["UBL-SR-24"] = input => AtMostOnce(input, "$.deliveryInformation", Cac + "Delivery"),
        ["UBL-SR-25"] = UblSr25,
        ["UBL-SR-26"] = input => InPaymentMeans(input, means => means.Elements(Cbc + "PaymentID").Count() > 1, "remittanceInformation"),
        ["UBL-SR-27"] = input => InPaymentMeans(input, means => means.Elements(Cbc + "PaymentMeansCode").Count() > 1, "paymentMeansTypeCode"),
        ["UBL-SR-28"] = input => InPaymentMeans(input, means => means.Elements(Cac + "PaymentMandate").Elements(Cbc + "ID").Count() > 1, "directDebit.mandateReferenceIdentifier"),
        ["UBL-SR-29"] = UblSr29,
        ["UBL-SR-30"] = input => AllowanceOrChargeReasons(input, isCharge: false),
        ["UBL-SR-31"] = input => AllowanceOrChargeReasons(input, isCharge: true),
        ["UBL-SR-32"] = UblSr32,
        ["UBL-SR-33"] = UblSr33,
        ["UBL-SR-34"] = input => InLines(input, line => line.Elements(Cbc + "Note").Count() > 1, "note"),
        ["UBL-SR-35"] = input => InLines(input, line => line.Elements(Cac + "OrderLineReference").Elements(Cbc + "LineID").Count() > 1, "purchaseOrderLineReference"),
        ["UBL-SR-36"] = input => InLines(input, line => line.Elements(Cac + "InvoicePeriod").Count() > 1, "period"),
        ["UBL-SR-37"] = input => InLines(input, line => line.Elements(Cac + "Price").Elements(Cac + "AllowanceCharge").Elements(Cbc + "Amount").Count() > 1, "priceDetails.priceDiscount"),
        ["UBL-SR-39"] = input => AtMostOnce(input, "$.projectReference", Cac + "ProjectReference", Cbc + "ID"),
        ["UBL-SR-40"] = input => AtMostOnce(input, "$.buyer.tradingName", [.. BuyerParty, Cac + "PartyName", Cbc + "Name"]),
        ["UBL-SR-42"] = UblSr42,
        ["UBL-SR-43"] = UblSr43,
        ["UBL-SR-44"] = input => BrokenAt(!input.IsCii && DistinctValues(input.Root.Descendants(Cbc + "PaymentID")) > 1, "$.paymentInstructions.remittanceInformation"),
        ["UBL-SR-45"] = input => AtMostOnce(input, "$.paymentDueDate", Cac + "PaymentMeans", Cbc + "PaymentDueDate"),
        ["UBL-SR-46"] = UblSr46,
        ["UBL-SR-47"] = input => BrokenAt(!input.IsCii && DistinctValues(input.Root.Descendants(Cbc + "PaymentMeansCode")) > 1, "$.paymentInstructions.paymentMeansTypeCode"),
        ["UBL-SR-48"] = input => InLines(input, line => line.Elements(Cac + "Item").Elements(Cac + "ClassifiedTaxCategory").Count() != 1, "vatInformation"),
        ["UBL-SR-49"] = input => AtMostOnce(input, "$.vatPointDateCode", Cac + "InvoicePeriod", Cbc + "DescriptionCode"),
        ["UBL-SR-50"] = input => InLines(input, line => line.Elements(Cac + "Item").Elements(Cbc + "Description").Count() > 1, "item.description"),
        ["UBL-SR-51"] = UblSr51,
        ["UBL-SR-52"] = input => InLines(input, line => line.Elements(Cac + "DocumentReference").Count() > 1, "objectIdentifier"),
        ["UBL-SR-53"] = UblSr53,
        ["UBL-SR-54"] = input => AtMostOnce(input, "$.paymentInstructions.paymentCard", Cac + "PaymentMeans", Cac + "CardAccount"),
        ["UBL-SR-55"] = input => AtMostOnce(input, "$.paymentInstructions.directDebit", Cac + "PaymentMeans", Cac + "PaymentMandate"),
        ["UBL-SR-56"] = input => AtMostOnce(input, "$.tenderOrLotReference", Cac + "OriginatorDocumentReference", Cbc + "ID"),
        ["UBL-SR-57"] = UblSr57,
        ["UBL-SR-58"] = UblSr58,
    };

    /// <summary>UBL-CR-002: the UBL version identifier, where there is one, is <c>2.1</c>.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblCr002(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var versions = FromRoot(input, Cbc + "UBLVersionID").ToList();

        return BrokenAt(!input.IsCii && versions.Count > 0 && !versions.Any(version => version.Value == "2.1"), RulePaths.Invoice);
    }

    /// <summary>UBL-CR-412: a UBL Invoice carries no due date in its payment means; it states the payment due date (BT-9) in <c>cbc:DueDate</c>.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblCr412(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!input.IsCii && !input.IsCreditNote && FromRoot(input, Cac + "PaymentMeans", Cbc + "PaymentDueDate").Any(), "$.paymentDueDate");
    }

    /// <summary>UBL-CR-665: the identifier of an additional document reference that is no invoiced object carries no scheme.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblCr665(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return FirstOf(input, input.Root.Descendants(Cac + "AdditionalDocumentReference")
            .Where(reference => reference.Elements(Cbc + "DocumentTypeCode").Any(code => code.Value != InvoicedObjectTypeCode) || reference.Element(Cbc + "DocumentTypeCode") is null)
            .Elements(Cbc + "ID")
            .Where(id => id.Attribute(SchemeIdAttribute) is not null));
    }

    /// <summary>UBL-CR-666: the additional document reference of the invoiced object identifier (BT-18) carries no attachment.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblCr666(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!input.IsCii && InvoicedObjectReferences(input).Elements(Cac + "Attachment").Any(), "$.invoicedObjectIdentifier");
    }

    /// <summary>UBL-CR-673: the additional document reference of the invoiced object identifier (BT-18) carries no document description.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblCr673(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!input.IsCii && InvoicedObjectReferences(input).Elements(Cbc + "DocumentDescription").Any(), "$.invoicedObjectIdentifier");
    }

    /// <summary>UBL-DT-18: no element carries the attribute <c>name</c> but the payment means code, where it holds the payment means text (BT-82).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblDt18(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return FirstOf(input, input.Root.DescendantsAndSelf().Where(element => element.Attribute("name") is not null && element.Name != Cbc + "PaymentMeansCode"));
    }

    /// <summary>UBL-SR-04: the invoiced object identifier (BT-18) occurs at most once.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr04(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!input.IsCii && FromRoot(input, Cac + "AdditionalDocumentReference").Where(IsInvoicedObject).Elements(Cbc + "ID").Count() > 1, "$.invoicedObjectIdentifier");
    }

    /// <summary>UBL-SR-18: the buyer VAT identifier (BT-48) occurs at most once.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr18(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return BrokenAt(!input.IsCii && TaxCompanyIds(FromRoot(input, BuyerParty), isVat: true).Count() > 1, "$.buyer.vatIdentifier");
    }

    /// <summary>UBL-SR-29: the bank assigned creditor identifier (BT-90), a party identifier of the scheme SEPA, occurs at most once.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr29(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var creditorIds = input.Root.Descendants(Cac + "PartyIdentification").Elements(Cbc + "ID")
            .Where(id => UpperCase(id.Attribute(SchemeIdAttribute)) == SepaScheme);

        return BrokenAt(!input.IsCii && creditorIds.Count() > 1, "$.paymentInstructions.directDebit.bankAssignedCreditorIdentifier");
    }

    /// <summary>UBL-SR-46: the payment means text (BT-82) occurs at most once.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr46(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var texts = FromRoot(input, Cac + "PaymentMeans", Cbc + "PaymentMeansCode").Where(code => code.Attribute("name") is not null);

        return BrokenAt(!input.IsCii && texts.Count() > 1, "$.paymentInstructions.paymentMeansText");
    }

    /// <summary>UBL-SR-57: the seller, the buyer, the payee and the seller's tax representative each carry at most one legal entity.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> UblSr57(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        (string Path, XName[] Party)[] parties =
        [
            ("$.seller", SellerParty),
            ("$.buyer", BuyerParty),
            ("$.payee", [Cac + "PayeeParty"]),
            ("$.sellerTaxRepresentative", [Cac + "TaxRepresentativeParty"]),
        ];

        return input.IsCii
            ? []
            : parties.Where(party => FromRoot(input, [.. party.Party, Cac + "PartyLegalEntity"]).Count() > 1).Select(party => party.Path).Take(1);
    }

    /// <summary>A rule broken when the root carries more than one element at <paramref name="path"/>.</summary>
    private static string[] AtMostOnce(RuleInput input, string at, params XName[] path) =>
        BrokenAt(!input.IsCii && FromRoot(input, path).Count() > 1, at);

    /// <summary>A rule broken when the seller carries more than one tax company identifier of VAT or, without <paramref name="isVat"/>, of another tax scheme.</summary>
    private static string[] SellerTaxCompanyIds(RuleInput input, bool isVat, string at) =>
        BrokenAt(!input.IsCii && TaxCompanyIds(FromRoot(input, SellerParty), isVat).Count() > 1, at);

    /// <summary>
    /// The company identifiers of the parties' tax schemes of VAT or, without
    /// <paramref name="isVat"/>, of another scheme, as
    /// <c>cac:PartyTaxScheme[cac:TaxScheme/upper-case(cbc:ID) = 'VAT']/cbc:CompanyID</c>
    /// selects them: a tax scheme without an identifier counts as another scheme.
    /// </summary>
    private static IEnumerable<XElement> TaxCompanyIds(IEnumerable<XElement> parties, bool isVat) =>
        parties.Elements(Cac + "PartyTaxScheme")
            .Where(scheme => scheme.Elements(Cac + "TaxScheme").Any(taxScheme => (UpperCase(taxScheme.Element(Cbc + "ID")) == VatScheme) == isVat))
            .Elements(Cbc + "CompanyID");

    /// <summary>The additional document references at any level of the type 130, compared exactly.</summary>
    private static IEnumerable<XElement> InvoicedObjectReferences(RuleInput input) =>
        input.Root.Descendants(Cac + "AdditionalDocumentReference").Where(IsInvoicedObject);

    /// <summary>Whether an additional document reference holds the invoiced object, as <c>cbc:DocumentTypeCode = '130'</c> tests it.</summary>
    private static bool IsInvoicedObject(XElement reference) => reference.Elements(Cbc + "DocumentTypeCode").Any(code => code.Value == InvoicedObjectTypeCode);

    /// <summary>The number of distinct values of the elements, as <c>count(distinct-values(...))</c> counts them.</summary>
    private static int DistinctValues(IEnumerable<XElement> elements) => elements.Select(element => element.Value).Distinct(StringComparer.Ordinal).Count();
}
