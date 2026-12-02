// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class CiiSyntaxRulesTests
{
    private static readonly XNamespace Rsm = "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100";
    private static readonly XNamespace Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";
    private static readonly XNamespace Udt = "urn:un:unece:uncefact:data:standard:UnqualifiedDataType:100";

    /// <summary>The findings of the rule <paramref name="id"/> on the document.</summary>
    private static IEnumerable<string> Check(string id, XElement root) => CiiSyntaxRules.All[id](root.Input());

    /// <summary>An additional referenced document of the type code, with what else it carries.</summary>
    private static string AdditionalDocument(string typeCode, string content = "") =>
        $"<ram:AdditionalReferencedDocument><ram:IssuerAssignedID>D-1</ram:IssuerAssignedID><ram:TypeCode>{typeCode}</ram:TypeCode>{content}</ram:AdditionalReferencedDocument>";

    /// <summary>The minimal CII invoice with <paramref name="fragment"/> added to the element at <paramref name="path"/> <paramref name="times"/> times.</summary>
    private static XElement CiiWith(string path, string fragment, int times = 1) =>
        RuleDocuments.Cii().With(path, string.Concat(Enumerable.Repeat(fragment, times)));

    public sealed class Parties
    {
        [Theory]
        [InlineData("CII-SR-449", "ApplicableHeaderTradeDelivery", "ShipToTradeParty", "$.deliveryInformation")]
        [InlineData("CII-SR-450", "ApplicableHeaderTradeAgreement", "BuyerTradeParty", "$.buyer.identifier")]
        [InlineData("CII-SR-451", "ApplicableHeaderTradeSettlement", "PayeeTradeParty", "$.payee.identifier")]
        public void Breaks_Where_The_Party_Carries_An_Identifier_And_A_Global_One(string id, string parent, string party, string path) =>
            Assert.Equal(
                [path],
                Check(id, CiiWith(parent, $"<ram:{party}><ram:ID>P-1</ram:ID><ram:GlobalID schemeID=\"0088\">4000001000005</ram:GlobalID></ram:{party}>")));

        [Theory]
        [InlineData("CII-SR-449", "ApplicableHeaderTradeDelivery", "ShipToTradeParty")]
        [InlineData("CII-SR-450", "ApplicableHeaderTradeAgreement", "BuyerTradeParty")]
        [InlineData("CII-SR-451", "ApplicableHeaderTradeSettlement", "PayeeTradeParty")]
        public void Holds_Where_The_Party_Carries_An_Identifier_Only(string id, string parent, string party) =>
            Assert.Empty(Check(id, CiiWith(parent, $"<ram:{party}><ram:ID>P-1</ram:ID></ram:{party}>")));

        [Fact]
        public void Breaks_Where_The_Seller_Contact_Carries_A_Person_And_A_Department() =>
            Assert.Equal(["$.seller.contact.contactPoint"], Check("CII-SR-465", CiiWith("SellerTradeParty/DefinedTradeContact", "<ram:DepartmentName>Sales</ram:DepartmentName>")));

        [Fact]
        public void Holds_Where_The_Seller_Contact_Carries_A_Person_Only() =>
            Assert.Empty(Check("CII-SR-465", RuleDocuments.Cii()));

        [Fact]
        public void Breaks_Where_The_Buyer_Contact_Carries_A_Person_And_A_Department() =>
            Assert.Equal(
                ["$.buyer.contact.contactPoint"],
                Check("CII-SR-466", CiiWith("BuyerTradeParty", "<ram:DefinedTradeContact><ram:PersonName>A</ram:PersonName><ram:DepartmentName>B</ram:DepartmentName></ram:DefinedTradeContact>")));

        [Fact]
        public void Holds_Where_The_Buyer_Contact_Carries_A_Department_Only() =>
            Assert.Empty(Check("CII-SR-466", CiiWith("BuyerTradeParty", "<ram:DefinedTradeContact><ram:DepartmentName>B</ram:DepartmentName></ram:DefinedTradeContact>")));
    }

    public sealed class AdditionalDocuments
    {
        [Theory]
        [InlineData("CII-SR-457", "50", "$.tenderOrLotReference")]
        [InlineData("CII-SR-458", "130", "$.invoicedObjectIdentifier")]
        public void Breaks_Where_The_Header_Carries_Two_Of_The_Type_Code(string id, string typeCode, string path) =>
            Assert.Equal([path], Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument(typeCode), 2)));

        [Theory]
        [InlineData("CII-SR-457", "50")]
        [InlineData("CII-SR-458", "130")]
        public void Holds_Where_The_Header_Carries_One_Of_The_Type_Code(string id, string typeCode) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument(typeCode))));

        [Fact]
        public void Breaks_Where_An_Invoice_Line_Carries_Two_Object_Identifiers() =>
            Assert.Equal(["$.lines[0]"], Check("CII-SR-474", CiiWith("SpecifiedLineTradeSettlement", AdditionalDocument("130"), 2)));

        [Fact]
        public void Holds_Where_An_Invoice_Line_Carries_One_Object_Identifier() =>
            Assert.Empty(Check("CII-SR-474", CiiWith("SpecifiedLineTradeSettlement", AdditionalDocument("130"))));

        [Theory]
        [InlineData("CII-SR-475", "<ram:Name>A</ram:Name>")]
        [InlineData("CII-SR-476", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>")]
        public void Breaks_Where_An_Attachment_Carries_Two(string id, string element) =>
            Assert.Equal(["$.additionalSupportingDocuments"], Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument(" 916 ", element + element))));

        [Theory]
        [InlineData("CII-SR-475", "<ram:Name>A</ram:Name>")]
        [InlineData("CII-SR-476", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>")]
        public void Holds_Where_An_Attachment_Carries_One(string id, string element) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument("916", element), 2)));

        [Theory]
        [InlineData("CII-SR-475", "<ram:Name>A</ram:Name>")]
        [InlineData("CII-SR-476", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>")]
        public void Holds_Where_A_Document_Of_Another_Type_Code_Carries_Two(string id, string element) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument("50", element + element))));

        [Theory]
        [InlineData("CII-DT-105", "filename=\"a.pdf\"")]
        [InlineData("CII-DT-106", "mimeCode=\"application/pdf\"")]
        public void Breaks_Where_An_Attached_Document_Lacks_The_Attribute(string id, string attributes) =>
            Assert.Equal(
                ["$.additionalSupportingDocuments"],
                Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument("916", $"<ram:AttachmentBinaryObject {attributes}>AA==</ram:AttachmentBinaryObject>"))));

        [Theory]
        [InlineData("CII-DT-105")]
        [InlineData("CII-DT-106")]
        public void Holds_Where_An_Attached_Document_Carries_Both_Attributes(string id) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeAgreement", AdditionalDocument("916", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>"))));
    }

    public sealed class Payment
    {
        private const string Card = "<ram:ApplicableTradeSettlementFinancialCard><ram:ID>1234</ram:ID></ram:ApplicableTradeSettlementFinancialCard>";
        private const string DebtorAccount = "<ram:PayerPartyDebtorFinancialAccount><ram:IBANID>DE02120300000000202051</ram:IBANID></ram:PayerPartyDebtorFinancialAccount>";

        [Fact]
        public void Breaks_Where_The_Payment_Means_Carry_Different_Type_Codes() =>
            Assert.Equal(["$.paymentInstructions.paymentMeansTypeCode"], Check("CII-SR-467", WithSecondPaymentMeans("<ram:TypeCode>30</ram:TypeCode>")));

        [Fact]
        public void Holds_Where_The_Payment_Means_Carry_The_Same_Type_Code_Around_Whitespace() =>
            Assert.Empty(Check("CII-SR-467", WithSecondPaymentMeans("<ram:TypeCode> 58 </ram:TypeCode>")));

        [Fact]
        public void Breaks_Where_The_Payment_Means_Carry_Different_Texts() =>
            Assert.Equal(
                ["$.paymentInstructions.paymentMeansText"],
                Check("CII-SR-468", WithSecondPaymentMeans("<ram:TypeCode>58</ram:TypeCode><ram:Information>B</ram:Information>").With("SpecifiedTradeSettlementPaymentMeans", "<ram:Information>A</ram:Information>")));

        [Fact]
        public void Holds_Where_The_Payment_Means_Carry_The_Same_Text() =>
            Assert.Empty(Check("CII-SR-468", WithSecondPaymentMeans("<ram:TypeCode>58</ram:TypeCode><ram:Information>A</ram:Information>").With("SpecifiedTradeSettlementPaymentMeans", "<ram:Information>A</ram:Information>")));

        [Theory]
        [InlineData(1, 0)]
        [InlineData(2, 1)]
        public void Reports_More_Than_One_Remittance_Information(int references, int findings) =>
            Assert.Equal(findings, Check("CII-SR-469", CiiWith("ApplicableHeaderTradeSettlement", "<ram:PaymentReference>R-1</ram:PaymentReference>", references)).Count());

        [Fact]
        public void Holds_Where_A_Credit_Transfer_Carries_An_Iban() =>
            Assert.Empty(Check("CII-SR-470", RuleDocuments.Cii()));

        [Fact]
        public void Holds_Where_A_Credit_Transfer_Carries_A_Proprietary_Identifier() =>
            Assert.Empty(Check("CII-SR-470", RuleDocuments.Cii().Without("PayeePartyCreditorFinancialAccount/IBANID").With("PayeePartyCreditorFinancialAccount", "<ram:ProprietaryID>123</ram:ProprietaryID>")));

        [Fact]
        public void Breaks_Where_A_Credit_Transfer_Carries_No_Account_Identifier() =>
            Assert.Equal(["$.paymentInstructions"], Check("CII-SR-470", RuleDocuments.Cii().Without("PayeePartyCreditorFinancialAccount/IBANID")));

        [Fact]
        public void Holds_Where_Another_Payment_Means_Carries_No_Account_Identifier() =>
            Assert.Empty(Check("CII-SR-470", RuleDocuments.Cii().Without("PayeePartyCreditorFinancialAccount/IBANID").Set("SpecifiedTradeSettlementPaymentMeans/TypeCode", "57")));

        [Theory]
        [InlineData("CII-SR-495", Card, "$.paymentInstructions.paymentCard")]
        [InlineData("CII-SR-496", DebtorAccount, "$.paymentInstructions.directDebit")]
        public void Breaks_Where_Two_Payment_Means_Carry_It(string id, string element, string path) =>
            Assert.Equal([path], Check(id, WithSecondPaymentMeans("<ram:TypeCode>58</ram:TypeCode>" + element).With("SpecifiedTradeSettlementPaymentMeans", element)));

        [Theory]
        [InlineData("CII-SR-495", Card)]
        [InlineData("CII-SR-496", DebtorAccount)]
        public void Holds_Where_One_Payment_Means_Carries_It(string id, string element) =>
            Assert.Empty(Check(id, WithSecondPaymentMeans("<ram:TypeCode>58</ram:TypeCode>" + element)));

        [Fact]
        public void Breaks_Where_The_Trade_Taxes_Carry_Different_Tax_Point_Date_Codes() =>
            Assert.Equal(
                ["$.vatPointDateCode"],
                Check("CII-SR-462", RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement/ApplicableTradeTax", "<ram:DueDateTypeCode>5</ram:DueDateTypeCode>").With("SpecifiedLineTradeSettlement/ApplicableTradeTax", "<ram:DueDateTypeCode>29</ram:DueDateTypeCode>")));

        [Fact]
        public void Holds_Where_The_Trade_Taxes_Carry_One_Tax_Point_Date_Code() =>
            Assert.Empty(Check("CII-SR-462", RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement/ApplicableTradeTax", "<ram:DueDateTypeCode>5</ram:DueDateTypeCode>").With("SpecifiedLineTradeSettlement/ApplicableTradeTax", "<ram:DueDateTypeCode>5</ram:DueDateTypeCode>")));

        /// <summary>The minimal CII invoice with a second payment means that carries <paramref name="content"/>.</summary>
        private static XElement WithSecondPaymentMeans(string content) =>
            CiiWith("ApplicableHeaderTradeSettlement", $"<ram:SpecifiedTradeSettlementPaymentMeans>{content}</ram:SpecifiedTradeSettlementPaymentMeans>");
    }
}
