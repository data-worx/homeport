// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>The syntax-bound rules of CII whose schematron context is the root element or an element of the header: what they carry together.</summary>
public static partial class CiiSyntaxRules
{
    /// <summary>UNTDID 1001: the type code of an additional referenced document that holds an attachment (BG-24).</summary>
    private const string AttachmentTypeCode = "916";

    /// <summary>UNTDID 1001: the type code of an additional referenced document that holds the invoiced object identifier (BT-18).</summary>
    private const string InvoicedObjectTypeCode = "130";

    /// <summary>UNTDID 1001: the type code of an additional referenced document that holds the tender or lot reference (BT-17).</summary>
    private const string TenderTypeCode = "50";

    /// <summary>Every rule of CII that is not in the table, by its identifier.</summary>
    private static Dictionary<string, Func<RuleInput, IEnumerable<string>>> Structural => new(StringComparer.Ordinal)
    {
        ["CII-SR-046"] = CiiSr046,
        ["CII-SR-090"] = CiiSr090,
        ["CII-SR-119"] = CiiSr119,
        ["CII-SR-449"] = input => At(HeaderDeliveries(input).Where(delivery => HasIdAndGlobalId(delivery, "ShipToTradeParty")), "$.deliveryInformation"),
        ["CII-SR-450"] = input => At(HeaderAgreements(input).Where(agreement => HasIdAndGlobalId(agreement, "BuyerTradeParty")), "$.buyer.identifier"),
        ["CII-SR-451"] = input => At(HeaderSettlements(input).Where(settlement => HasIdAndGlobalId(settlement, "PayeeTradeParty")), "$.payee.identifier"),
        ["CII-SR-457"] = input => At(HeaderAgreements(input).Where(agreement => TypedDocuments(agreement, TenderTypeCode) > 1), "$.tenderOrLotReference"),
        ["CII-SR-458"] = input => At(HeaderAgreements(input).Where(agreement => TypedDocuments(agreement, InvoicedObjectTypeCode) > 1), "$.invoicedObjectIdentifier"),
        ["CII-SR-462"] = CiiSr462,
        ["CII-SR-463"] = CiiSr463,
        ["CII-SR-465"] = input => At(HeaderAgreements(input).Where(agreement => HasPersonAndDepartment(agreement, "SellerTradeParty")), "$.seller.contact.contactPoint"),
        ["CII-SR-466"] = input => At(HeaderAgreements(input).Where(agreement => HasPersonAndDepartment(agreement, "BuyerTradeParty")), "$.buyer.contact.contactPoint"),
        ["CII-SR-467"] = input => At(Root(input).Where(_ => DifferFromFirst(PaymentMeans(input).Elements(Ram + "TypeCode"))), "$.paymentInstructions.paymentMeansTypeCode"),
        ["CII-SR-468"] = input => At(Root(input).Where(_ => DifferFromFirst(PaymentMeans(input).Elements(Ram + "Information"))), "$.paymentInstructions.paymentMeansText"),
        ["CII-SR-469"] = input => At(
            Root(input).Where(root => root.Descendants(Ram + "ApplicableHeaderTradeSettlement").Elements(Ram + "PaymentReference").Count() > 1),
            "$.paymentInstructions.remittanceInformation"),
        ["CII-SR-470"] = CiiSr470,
        ["CII-SR-474"] = CiiSr474,
        ["CII-SR-475"] = input => At(HeaderAdditionalDocuments(input).Where(document => IsAttachment(document) && document.Elements(Ram + "Name").Count() > 1), "$.additionalSupportingDocuments"),
        ["CII-SR-476"] = input => At(
            HeaderAdditionalDocuments(input).Where(document => IsAttachment(document) && document.Elements(Ram + "AttachmentBinaryObject").Count() > 1),
            "$.additionalSupportingDocuments"),
        ["CII-SR-495"] = input => At(
            Root(input).Where(_ => PaymentMeans(input).Elements(Ram + "ApplicableTradeSettlementFinancialCard").Count() > 1),
            "$.paymentInstructions.paymentCard"),
        ["CII-SR-496"] = input => At(
            Root(input).Where(_ => PaymentMeans(input).Elements(Ram + "PayerPartyDebtorFinancialAccount").Count() > 1),
            "$.paymentInstructions.directDebit"),
        ["CII-DT-015"] = input => ReferencedDocumentRule(input, "URIID", document => IsAdditional(document, AttachmentTypeCode)),
        ["CII-DT-018"] = input => ReferencedDocumentRule(input, "TypeCode", document => IsAdditional(document, TenderTypeCode, InvoicedObjectTypeCode, AttachmentTypeCode)),
        ["CII-DT-021"] = input => ReferencedDocumentRule(input, "Name", document => IsAdditional(document, AttachmentTypeCode)),
        ["CII-DT-022"] = input => ReferencedDocumentRule(input, "AttachmentBinaryObject", document => IsAdditional(document, AttachmentTypeCode)),
        ["CII-DT-024"] = input => ReferencedDocumentRule(input, "ReferenceTypeCode", document => IsAdditional(document, InvoicedObjectTypeCode)),
        ["CII-DT-027"] = input => ReferencedDocumentRule(input, "FormattedIssueDateTime", document => document.Name == Ram + "InvoiceReferencedDocument"),
        ["CII-DT-033"] = CiiDt033,
        ["CII-DT-037"] = CiiDt037,
        ["CII-DT-041"] = input => TradeTaxRule(input, "BasisAmount", tax => tax.Ancestors(Ram + "ApplicableHeaderTradeSettlement").Any()),
        ["CII-DT-052"] = input => TradeTaxRule(input, "ExemptionReasonCode", tax => tax.Name == Ram + "ApplicableTradeTax"),
        ["CII-DT-054"] = input => TradeTaxRule(input, "TaxPointDate", tax => tax.Ancestors(Ram + "ApplicableHeaderTradeSettlement").Any()),
        ["CII-DT-058"] = input => TradeTaxRule(input, "DueDateTypeCode", tax => tax.Ancestors(Ram + "ApplicableHeaderTradeSettlement").Any()),
        ["CII-DT-097"] = CiiDt097,
        ["CII-DT-098"] = input => TradeTaxRule(input, "ExemptionReason", tax => tax.Name == Ram + "ApplicableTradeTax"),
        ["CII-DT-105"] = input => At(HeaderAttachments(input).Where(attachment => attachment.Attribute("mimeCode") is null), "$.additionalSupportingDocuments"),
        ["CII-DT-106"] = input => At(HeaderAttachments(input).Where(attachment => attachment.Attribute("filename") is null), "$.additionalSupportingDocuments"),
    };

    /// <summary>CII-SR-462: the trade taxes at any level carry at most one distinct value added tax point date code (BT-8).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr462(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var codes = Root(input).Descendants(Ram + "ApplicableTradeTax").Elements(Ram + "DueDateTypeCode")
            .Select(code => code.Value).Distinct(StringComparer.Ordinal).Count();

        return At(HeaderSettlements(input).Where(_ => codes > 1), "$.vatPointDateCode");
    }

    /// <summary>CII-SR-470: a payment means of a credit transfer, type code 30 or 58, carries a payment account identifier (BT-84), as an IBAN or a proprietary one.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr470(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return At(
            HeaderSettlements(input).Elements(Ram + "SpecifiedTradeSettlementPaymentMeans")
                .Where(means => CreditTransferCodes.Contains(NormalizeSpace(means.Element(Ram + "TypeCode")?.Value), StringComparer.Ordinal)
                    && !means.Elements(Ram + "PayeePartyCreditorFinancialAccount").Elements().Any(id => id.Name == Ram + "IBANID" || id.Name == Ram + "ProprietaryID")),
            "$.paymentInstructions");
    }

    /// <summary>Whether the party below <paramref name="parent"/> carries both an identifier and a global identifier, the one thing <c>(not(ID) and GlobalID) or (ID and not(GlobalID)) or (not(ID) and not(GlobalID))</c> rules out.</summary>
    private static bool HasIdAndGlobalId(XElement parent, string party) =>
        parent.Elements(Ram + party).Elements(Ram + "ID").Any() && parent.Elements(Ram + party).Elements(Ram + "GlobalID").Any();

    /// <summary>Whether the contacts of the party below the header trade agreement carry both a person name and a department name.</summary>
    private static bool HasPersonAndDepartment(XElement agreement, string party)
    {
        var contacts = agreement.Elements(Ram + party).Elements(Ram + "DefinedTradeContact").ToList();

        return contacts.Elements(Ram + "PersonName").Any() && contacts.Elements(Ram + "DepartmentName").Any();
    }

    /// <summary>The number of additional referenced documents of the header trade agreement of the type code, compared exactly, as <c>ram:TypeCode = '…'</c> tests it.</summary>
    private static int TypedDocuments(XElement agreement, string typeCode) =>
        agreement.Elements(Ram + "AdditionalReferencedDocument").Count(document => HasTypeCode(document, typeCode));

    /// <summary>Whether the values, each as <c>normalize-space</c> returns it, include one that differs from the first.</summary>
    private static bool DifferFromFirst(IEnumerable<XElement> elements)
    {
        var values = elements.Select(element => NormalizeSpace(element.Value)).ToList();

        return values.Any(value => !string.Equals(value, values[0], StringComparison.Ordinal));
    }

    /// <summary>Whether an additional referenced document holds an attachment, as <c>normalize-space(ram:TypeCode) = '916'</c> tests it.</summary>
    private static bool IsAttachment(XElement document) => NormalizeSpace(document.Element(Ram + "TypeCode")?.Value) == AttachmentTypeCode;

    /// <summary>Whether the element carries a type code that is one of <paramref name="typeCodes"/>, compared exactly.</summary>
    private static bool HasTypeCode(XElement element, params string[] typeCodes) =>
        element.Elements(Ram + "TypeCode").Any(code => typeCodes.Contains(code.Value, StringComparer.Ordinal));
}
