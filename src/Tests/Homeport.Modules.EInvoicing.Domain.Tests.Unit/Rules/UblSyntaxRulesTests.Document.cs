// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class UblSyntaxRulesTests
{
    private const string Contract = "<cac:ContractDocumentReference><cbc:ID>C-1</cbc:ID></cac:ContractDocumentReference>";
    private const string ReceivingAdvice = "<cac:ReceiptDocumentReference><cbc:ID>R-1</cbc:ID></cac:ReceiptDocumentReference>";
    private const string DespatchAdvice = "<cac:DespatchDocumentReference><cbc:ID>D-1</cbc:ID></cac:DespatchDocumentReference>";
    private const string InvoicedObject = "<cac:AdditionalDocumentReference><cbc:ID>O-1</cbc:ID><cbc:DocumentTypeCode>130</cbc:DocumentTypeCode></cac:AdditionalDocumentReference>";
    private const string PaymentTerms = "<cac:PaymentTerms><cbc:Note>30 days</cbc:Note></cac:PaymentTerms>";
    private const string InvoicePeriod = "<cac:InvoicePeriod><cbc:StartDate>2026-11-01</cbc:StartDate></cac:InvoicePeriod>";
    private const string Project = "<cac:ProjectReference><cbc:ID>P-1</cbc:ID></cac:ProjectReference>";
    private const string Tender = "<cac:OriginatorDocumentReference><cbc:ID>T-1</cbc:ID></cac:OriginatorDocumentReference>";
    private const string Payee = "<cac:PayeeParty><cac:PartyName><cbc:Name>Payee</cbc:Name></cac:PartyName></cac:PayeeParty>";
    private const string VatScheme = "<cac:PartyTaxScheme><cbc:CompanyID>DE987654321</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>";
    private const string OtherScheme = "<cac:PartyTaxScheme><cbc:CompanyID>12/345/67890</cbc:CompanyID><cac:TaxScheme><cbc:ID>FC</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>";

    /// <summary>The findings of the rule <paramref name="id"/> on the document.</summary>
    private static IEnumerable<string> Check(string id, XElement root) => UblSyntaxRules.All[id](root.Input());

    /// <summary>The minimal UBL Invoice with <paramref name="fragment"/> added to the element at <paramref name="path"/> <paramref name="times"/> times.</summary>
    private static XElement UblWith(string path, string fragment, int times = 1) =>
        RuleDocuments.Ubl().With(path, string.Concat(Enumerable.Repeat(fragment, times)));

    /// <summary>The minimal UBL Invoice with a second payment means of the code 58 that carries <paramref name="content"/>, and <paramref name="content"/> added to the first.</summary>
    private static XElement UblWithTwoPaymentMeans(string content, string secondContent) =>
        RuleDocuments.Ubl().With("PaymentMeans", content).With("Invoice", $"<cac:PaymentMeans><cbc:PaymentMeansCode>58</cbc:PaymentMeansCode>{secondContent}</cac:PaymentMeans>");

    public sealed class AtMostOnceAtTheRoot
    {
        public static TheoryData<string, string, string, int, string> Cases { get; } = new()
        {
            { "UBL-SR-01", "Invoice", Contract, 0, "$.contractReference" },
            { "UBL-SR-02", "Invoice", ReceivingAdvice, 0, "$.receivingAdviceReference" },
            { "UBL-SR-03", "Invoice", DespatchAdvice, 0, "$.despatchAdviceReference" },
            { "UBL-SR-04", "Invoice", InvoicedObject, 0, "$.invoicedObjectIdentifier" },
            { "UBL-SR-05", "Invoice", PaymentTerms, 0, "$.paymentTerms" },
            { "UBL-SR-08", "Invoice", InvoicePeriod, 0, "$.invoicingPeriod" },
            { "UBL-SR-09", "AccountingSupplierParty/Party/PartyLegalEntity", "<cbc:RegistrationName>Seller</cbc:RegistrationName>", 1, "$.seller.name" },
            { "UBL-SR-10", "AccountingSupplierParty/Party", "<cac:PartyName><cbc:Name>Trade</cbc:Name></cac:PartyName>", 0, "$.seller.tradingName" },
            { "UBL-SR-11", "AccountingSupplierParty/Party/PartyLegalEntity", "<cbc:CompanyID>HRB 1</cbc:CompanyID>", 0, "$.seller.legalRegistrationIdentifier" },
            { "UBL-SR-12", "AccountingSupplierParty/Party", VatScheme, 1, "$.seller.vatIdentifier" },
            { "UBL-SR-13", "AccountingSupplierParty/Party", OtherScheme, 0, "$.seller.taxRegistrationIdentifier" },
            { "UBL-SR-14", "AccountingSupplierParty/Party/PartyLegalEntity", "<cbc:CompanyLegalForm>GmbH</cbc:CompanyLegalForm>", 0, "$.seller.additionalLegalInformation" },
            { "UBL-SR-15", "AccountingCustomerParty/Party/PartyLegalEntity", "<cbc:RegistrationName>Buyer</cbc:RegistrationName>", 1, "$.buyer.name" },
            { "UBL-SR-16", "AccountingCustomerParty/Party", "<cac:PartyIdentification><cbc:ID>B-1</cbc:ID></cac:PartyIdentification>", 0, "$.buyer.identifier" },
            { "UBL-SR-17", "AccountingCustomerParty/Party/PartyLegalEntity", "<cbc:CompanyID>HRB 2</cbc:CompanyID>", 0, "$.buyer.legalRegistrationIdentifier" },
            { "UBL-SR-18", "AccountingCustomerParty/Party", VatScheme, 0, "$.buyer.vatIdentifier" },
            { "UBL-SR-24", "Invoice", "<cac:Delivery><cbc:ActualDeliveryDate>2026-11-24</cbc:ActualDeliveryDate></cac:Delivery>", 1, "$.deliveryInformation" },
            { "UBL-SR-39", "Invoice", Project, 0, "$.projectReference" },
            { "UBL-SR-40", "AccountingCustomerParty/Party", "<cac:PartyName><cbc:Name>Trade</cbc:Name></cac:PartyName>", 0, "$.buyer.tradingName" },
            { "UBL-SR-56", "Invoice", Tender, 0, "$.tenderOrLotReference" },
        };

        // The path, the fragment of one occurrence, how many the minimal invoice carries already, and where a finding points.
        [Theory]
        [MemberData(nameof(Cases))]
        public void Holds_For_One(string id, string path, string fragment, int carried, string expected)
        {
            _ = expected;

            Assert.Empty(Check(id, UblWith(path, fragment, times: 1 - carried)));
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Breaks_For_Two(string id, string path, string fragment, int carried, string expected) =>
            Assert.Equal([expected], Check(id, UblWith(path, fragment, times: 2 - carried)));
    }

    public sealed class UblCr002
    {
        [Fact]
        public void Holds_For_Version_2_1() => Assert.Empty(Check("UBL-CR-002", UblWith("Invoice", "<cbc:UBLVersionID>2.1</cbc:UBLVersionID>")));

        [Fact]
        public void Breaks_For_Another_Version() => Assert.Equal(["$"], Check("UBL-CR-002", UblWith("Invoice", "<cbc:UBLVersionID>2.0</cbc:UBLVersionID>")));
    }

    public sealed class UblCr412
    {
        private const string DueDate = "<cbc:PaymentDueDate>2026-12-01</cbc:PaymentDueDate>";

        [Fact]
        public void Holds_For_A_Credit_Note() => Assert.Empty(Check("UBL-CR-412", RuleDocuments.UblCreditNote().With("PaymentMeans", DueDate)));

        [Fact]
        public void Breaks_For_An_Invoice() => Assert.Equal(["$.paymentDueDate"], Check("UBL-CR-412", UblWith("PaymentMeans", DueDate)));
    }

    public sealed class UblCr665
    {
        [Fact]
        public void Holds_For_The_Scheme_Of_The_Invoiced_Object() =>
            Assert.Empty(Check("UBL-CR-665", RuleDocuments.Ubl().With("Invoice", InvoicedObject).SetAttribute("AdditionalDocumentReference/ID", "schemeID", "AAA")));

        [Fact]
        public void Breaks_For_The_Scheme_Of_A_Supporting_Document() =>
            Assert.Equal(["$"], Check("UBL-CR-665", UblWith("Invoice", "<cac:AdditionalDocumentReference><cbc:ID schemeID=\"AAA\">S-1</cbc:ID></cac:AdditionalDocumentReference>")));
    }

    public sealed class UblCr666
    {
        [Fact]
        public void Holds_For_An_Invoiced_Object_Without_Attachment() => Assert.Empty(Check("UBL-CR-666", UblWith("Invoice", InvoicedObject)));

        [Fact]
        public void Breaks_For_An_Invoiced_Object_With_Attachment() =>
            Assert.Equal(["$.invoicedObjectIdentifier"], Check("UBL-CR-666", UblWith("Invoice", InvoicedObject).With("AdditionalDocumentReference", "<cac:Attachment />")));
    }

    public sealed class UblCr673
    {
        [Fact]
        public void Holds_For_An_Invoiced_Object_Without_Description() => Assert.Empty(Check("UBL-CR-673", UblWith("Invoice", InvoicedObject)));

        [Fact]
        public void Breaks_For_An_Invoiced_Object_With_Description() =>
            Assert.Equal(
                ["$.invoicedObjectIdentifier"],
                Check("UBL-CR-673", UblWith("Invoice", InvoicedObject).With("AdditionalDocumentReference", "<cbc:DocumentDescription>Meter</cbc:DocumentDescription>")));
    }

    public sealed class UblDt18
    {
        [Fact]
        public void Holds_For_The_Name_Of_The_Payment_Means_Code() =>
            Assert.Empty(Check("UBL-DT-18", RuleDocuments.Ubl().SetAttribute("PaymentMeansCode", "name", "Transfer")));

        [Fact]
        public void Breaks_For_The_Name_Of_Another_Element() =>
            Assert.Equal(["$.lines[0]"], Check("UBL-DT-18", RuleDocuments.Ubl().SetAttribute("Item/Name", "name", "Item")));
    }

    public sealed class UblSr19
    {
        [Fact]
        public void Holds_For_A_Payee_Other_Than_The_Seller() => Assert.Empty(Check("UBL-SR-19", UblWith("Invoice", Payee)));

        [Fact]
        public void Breaks_For_Two_Payee_Names() =>
            Assert.Equal(["$.payee.name"], Check("UBL-SR-19", UblWith("Invoice", Payee).With("PayeeParty", "<cac:PartyName><cbc:Name>Other</cbc:Name></cac:PartyName>")));

        [Fact]
        public void Breaks_For_A_Payee_Named_As_The_Seller() =>
            Assert.Equal(["$.payee.name"], Check("UBL-SR-19", UblWith("Invoice", Payee).Set("PayeeParty/PartyName/Name", "Seller")));
    }

    public sealed class UblSr20
    {
        private const string Identifier = "<cac:PartyIdentification><cbc:ID>P-1</cbc:ID></cac:PartyIdentification>";

        [Fact]
        public void Holds_For_One_Identifier_And_A_Creditor_Identifier() =>
            Assert.Empty(Check("UBL-SR-20", UblWith("Invoice", Payee).With("PayeeParty", Identifier + "<cac:PartyIdentification><cbc:ID schemeID=\"SEPA\">DE98ZZZ09999999999</cbc:ID></cac:PartyIdentification>")));

        [Fact]
        public void Breaks_For_Two_Identifiers() =>
            Assert.Equal(["$.payee.identifier"], Check("UBL-SR-20", UblWith("Invoice", Payee).With("PayeeParty", Identifier + Identifier)));
    }

    public sealed class UblSr21
    {
        private const string LegalEntity = "<cac:PartyLegalEntity><cbc:CompanyID>HRB 3</cbc:CompanyID></cac:PartyLegalEntity>";

        [Fact]
        public void Holds_For_One_Legal_Registration_Identifier() => Assert.Empty(Check("UBL-SR-21", UblWith("Invoice", Payee).With("PayeeParty", LegalEntity)));

        [Fact]
        public void Breaks_For_Two_Legal_Registration_Identifiers() =>
            Assert.Equal(["$.payee.legalRegistrationIdentifier"], Check("UBL-SR-21", UblWith("Invoice", Payee).With("PayeeParty", LegalEntity + LegalEntity)));
    }

    public sealed class UblSr29
    {
        private const string Creditor = "<cac:PartyIdentification><cbc:ID schemeID=\"SEPA\">DE98ZZZ09999999999</cbc:ID></cac:PartyIdentification>";

        [Fact]
        public void Holds_For_One_Creditor_Identifier() => Assert.Empty(Check("UBL-SR-29", UblWith("AccountingSupplierParty/Party", Creditor)));

        [Fact]
        public void Breaks_For_Two_Creditor_Identifiers_Whatever_The_Case_Of_The_Scheme() =>
            Assert.Equal(
                ["$.paymentInstructions.directDebit.bankAssignedCreditorIdentifier"],
                Check("UBL-SR-29", UblWith("AccountingSupplierParty/Party", Creditor + Creditor.Replace("SEPA", "sepa", StringComparison.Ordinal))));
    }

    public sealed class UblSr44
    {
        [Fact]
        public void Holds_For_The_Same_Remittance_Information_In_Two_Payment_Means() =>
            Assert.Empty(Check("UBL-SR-44", UblWithTwoPaymentMeans("<cbc:PaymentID>R-1</cbc:PaymentID>", "<cbc:PaymentID>R-1</cbc:PaymentID>")));

        [Fact]
        public void Breaks_For_Two_Distinct_Remittance_Informations() =>
            Assert.Equal(
                ["$.paymentInstructions.remittanceInformation"],
                Check("UBL-SR-44", UblWithTwoPaymentMeans("<cbc:PaymentID>R-1</cbc:PaymentID>", "<cbc:PaymentID>R-2</cbc:PaymentID>")));
    }

    public sealed class UblSr45
    {
        private const string DueDate = "<cbc:PaymentDueDate>2026-12-01</cbc:PaymentDueDate>";

        [Fact]
        public void Holds_For_One_Due_Date() => Assert.Empty(Check("UBL-SR-45", UblWithTwoPaymentMeans(DueDate, string.Empty)));

        [Fact]
        public void Breaks_For_Two_Due_Dates() => Assert.Equal(["$.paymentDueDate"], Check("UBL-SR-45", UblWithTwoPaymentMeans(DueDate, DueDate)));
    }

    public sealed class UblSr46
    {
        [Fact]
        public void Holds_For_One_Payment_Means_Text() =>
            Assert.Empty(Check("UBL-SR-46", UblWithTwoPaymentMeans(string.Empty, string.Empty).SetAttribute("PaymentMeansCode", "name", "Transfer")));

        [Fact]
        public void Breaks_For_Two_Payment_Means_Texts()
        {
            var document = UblWithTwoPaymentMeans(string.Empty, string.Empty);
            foreach (var code in document.Descendants().Where(element => element.Name.LocalName == "PaymentMeansCode"))
            {
                code.SetAttributeValue("name", "Transfer");
            }

            Assert.Equal(["$.paymentInstructions.paymentMeansText"], Check("UBL-SR-46", document));
        }
    }

    public sealed class UblSr47
    {
        [Fact]
        public void Holds_For_Two_Equal_Payment_Means_Codes() => Assert.Empty(Check("UBL-SR-47", UblWithTwoPaymentMeans(string.Empty, string.Empty)));

        [Fact]
        public void Breaks_For_Two_Distinct_Payment_Means_Codes() =>
            Assert.Equal(
                ["$.paymentInstructions.paymentMeansTypeCode"],
                Check("UBL-SR-47", RuleDocuments.Ubl().With("Invoice", "<cac:PaymentMeans><cbc:PaymentMeansCode>30</cbc:PaymentMeansCode></cac:PaymentMeans>")));
    }

    public sealed class UblSr49
    {
        [Fact]
        public void Holds_For_One_Tax_Point_Date_Code() =>
            Assert.Empty(Check("UBL-SR-49", UblWith("Invoice", "<cac:InvoicePeriod><cbc:DescriptionCode>3</cbc:DescriptionCode></cac:InvoicePeriod>")));

        [Fact]
        public void Breaks_For_Two_Tax_Point_Date_Codes() =>
            Assert.Equal(
                ["$.vatPointDateCode"],
                Check("UBL-SR-49", UblWith("Invoice", "<cac:InvoicePeriod><cbc:DescriptionCode>3</cbc:DescriptionCode><cbc:DescriptionCode>35</cbc:DescriptionCode></cac:InvoicePeriod>")));
    }

    public sealed class UblSr54
    {
        private const string Card = "<cac:CardAccount><cbc:PrimaryAccountNumberID>1234</cbc:PrimaryAccountNumberID><cbc:NetworkID>VISA</cbc:NetworkID></cac:CardAccount>";

        [Fact]
        public void Holds_For_One_Card() => Assert.Empty(Check("UBL-SR-54", UblWithTwoPaymentMeans(Card, string.Empty)));

        [Fact]
        public void Breaks_For_Two_Cards() => Assert.Equal(["$.paymentInstructions.paymentCard"], Check("UBL-SR-54", UblWithTwoPaymentMeans(Card, Card)));
    }

    public sealed class UblSr55
    {
        private const string Mandate = "<cac:PaymentMandate><cbc:ID>M-1</cbc:ID></cac:PaymentMandate>";

        [Fact]
        public void Holds_For_One_Mandate() => Assert.Empty(Check("UBL-SR-55", UblWithTwoPaymentMeans(Mandate, string.Empty)));

        [Fact]
        public void Breaks_For_Two_Mandates() => Assert.Equal(["$.paymentInstructions.directDebit"], Check("UBL-SR-55", UblWithTwoPaymentMeans(Mandate, Mandate)));
    }

    public sealed class UblSr57
    {
        private const string LegalEntity = "<cac:PartyLegalEntity><cbc:RegistrationName>Seller</cbc:RegistrationName></cac:PartyLegalEntity>";

        [Fact]
        public void Holds_For_One_Legal_Entity_Per_Party() => Assert.Empty(Check("UBL-SR-57", UblWith("Invoice", Payee).With("PayeeParty", LegalEntity)));

        [Fact]
        public void Breaks_For_Two_Legal_Entities_Of_A_Party() =>
            Assert.Equal(["$.payee"], Check("UBL-SR-57", UblWith("Invoice", Payee).With("PayeeParty", LegalEntity + LegalEntity)));
    }
}
