// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class CiiSyntaxRulesTests
{
    public sealed class Items
    {
        [Fact]
        public void Breaks_Where_A_Standard_Identifier_Carries_No_Scheme() =>
            Assert.Equal(["$.lines[0]"], Check("CII-SR-046", CiiWith("SpecifiedTradeProduct", "<ram:GlobalID>4000001000005</ram:GlobalID>")));

        [Fact]
        public void Holds_Where_A_Standard_Identifier_Carries_A_Scheme() =>
            Assert.Empty(Check("CII-SR-046", CiiWith("SpecifiedTradeProduct", "<ram:GlobalID schemeID=\"0160\">4000001000005</ram:GlobalID>")));

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        [InlineData(2, 1)]
        public void Reports_A_Country_Of_Origin_Without_Exactly_One_Identifier(int identifiers, int findings) =>
            Assert.Equal(
                findings,
                Check("CII-SR-090", CiiWith("SpecifiedTradeProduct", $"<ram:OriginTradeCountry>{string.Concat(Enumerable.Repeat("<ram:ID>DE</ram:ID>", identifiers))}</ram:OriginTradeCountry>")).Count());

        [Fact]
        public void Holds_Where_The_Item_Names_No_Country_Of_Origin() =>
            Assert.Empty(Check("CII-SR-090", RuleDocuments.Cii()));

        [Fact]
        public void Holds_Where_The_Gross_Price_Carries_A_Price_Discount() =>
            Assert.Empty(Check("CII-SR-119", WithPriceAllowance("<ram:ChargeIndicator><udt:Indicator>false</udt:Indicator></ram:ChargeIndicator><ram:ActualAmount>1</ram:ActualAmount>")));

        [Fact]
        public void Holds_Where_The_Gross_Price_Carries_No_Allowance_Or_Charge() =>
            Assert.Empty(Check("CII-SR-119", RuleDocuments.Cii()));

        [Theory]
        [InlineData("<ram:ChargeIndicator><udt:Indicator>true</udt:Indicator></ram:ChargeIndicator><ram:ActualAmount>1</ram:ActualAmount>")]
        [InlineData("<ram:ChargeIndicator><udt:Indicator>false</udt:Indicator></ram:ChargeIndicator>")]
        [InlineData("<ram:ActualAmount>1</ram:ActualAmount>")]
        public void Breaks_Where_The_Gross_Price_Carries_Anything_But_A_Price_Discount(string content) =>
            Assert.Equal(["$.lines[0]"], Check("CII-SR-119", WithPriceAllowance(content)));

        [Fact]
        public void Breaks_Where_An_Allowance_Carries_No_Charge_Indicator() =>
            Assert.Equal(["$"], Check("CII-SR-463", CiiWith("ApplicableHeaderTradeSettlement", "<ram:SpecifiedTradeAllowanceCharge><ram:ActualAmount>1</ram:ActualAmount></ram:SpecifiedTradeAllowanceCharge>")));

        [Fact]
        public void Holds_Where_An_Allowance_Carries_A_Charge_Indicator() =>
            Assert.Empty(Check("CII-SR-463", CiiWith("ApplicableHeaderTradeSettlement", "<ram:SpecifiedTradeAllowanceCharge><ram:ChargeIndicator><udt:Indicator>false</udt:Indicator></ram:ChargeIndicator></ram:SpecifiedTradeAllowanceCharge>")));

        /// <summary>The minimal CII invoice with an allowance or charge of the gross price that carries <paramref name="content"/>.</summary>
        private static System.Xml.Linq.XElement WithPriceAllowance(string content) =>
            CiiWith("SpecifiedLineTradeAgreement", $"<ram:GrossPriceProductTradePrice><ram:ChargeAmount>2</ram:ChargeAmount><ram:AppliedTradeAllowanceCharge>{content}</ram:AppliedTradeAllowanceCharge></ram:GrossPriceProductTradePrice>");
    }

    public sealed class ReferencedDocuments
    {
        [Theory]
        [InlineData("CII-DT-015", "<ram:URIID>https://example.org</ram:URIID>", "916")]
        [InlineData("CII-DT-018", "", "130")]
        [InlineData("CII-DT-021", "<ram:Name>A</ram:Name>", "916")]
        [InlineData("CII-DT-022", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>", "916")]
        [InlineData("CII-DT-024", "<ram:ReferenceTypeCode>AAB</ram:ReferenceTypeCode>", "130")]
        public void Holds_For_An_Additional_Document_Of_The_Type_Code_That_May_Carry_It(string id, string element, string typeCode) =>
            Assert.Empty(Check(id, CiiWith("SpecifiedLineTradeSettlement", AdditionalDocument(typeCode, element))));

        [Theory]
        [InlineData("CII-DT-015", "<ram:URIID>https://example.org</ram:URIID>", "130")]
        [InlineData("CII-DT-018", "", "1")]
        [InlineData("CII-DT-021", "<ram:Name>A</ram:Name>", "130")]
        [InlineData("CII-DT-022", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject>", "130")]
        [InlineData("CII-DT-024", "<ram:ReferenceTypeCode>AAB</ram:ReferenceTypeCode>", "916")]
        public void Breaks_For_An_Additional_Document_Of_Another_Type_Code(string id, string element, string typeCode) =>
            Assert.Equal(["$.lines[0]"], Check(id, CiiWith("SpecifiedLineTradeSettlement", AdditionalDocument(typeCode, element))));

        [Theory]
        [InlineData("CII-DT-015", "<ram:URIID>https://example.org</ram:URIID>")]
        [InlineData("CII-DT-018", "<ram:TypeCode>916</ram:TypeCode>")]
        [InlineData("CII-DT-021", "<ram:Name>A</ram:Name>")]
        [InlineData("CII-DT-024", "<ram:ReferenceTypeCode>AAB</ram:ReferenceTypeCode>")]
        [InlineData("CII-DT-027", "<ram:FormattedIssueDateTime><qdt:DateTimeString xmlns:qdt=\"urn:un:unece:uncefact:data:standard:QualifiedDataType:100\" format=\"102\">20261101</qdt:DateTimeString></ram:FormattedIssueDateTime>")]
        public void Breaks_For_Another_Referenced_Document(string id, string element) =>
            Assert.Equal(["$"], Check(id, CiiWith("ApplicableHeaderTradeAgreement", $"<ram:BuyerOrderReferencedDocument><ram:IssuerAssignedID>O-1</ram:IssuerAssignedID>{element}</ram:BuyerOrderReferencedDocument>")));

        [Fact]
        public void Holds_Where_A_Preceding_Invoice_Carries_Its_Issue_Date() =>
            Assert.Empty(Check(
                "CII-DT-027",
                CiiWith("ApplicableHeaderTradeSettlement", "<ram:InvoiceReferencedDocument><ram:IssuerAssignedID>0</ram:IssuerAssignedID><ram:FormattedIssueDateTime><qdt:DateTimeString xmlns:qdt=\"urn:un:unece:uncefact:data:standard:QualifiedDataType:100\" format=\"102\">20261101</qdt:DateTimeString></ram:FormattedIssueDateTime></ram:InvoiceReferencedDocument>")));

        [Theory]
        [InlineData("CII-DT-015")]
        [InlineData("CII-DT-018")]
        [InlineData("CII-DT-021")]
        [InlineData("CII-DT-022")]
        [InlineData("CII-DT-024")]
        [InlineData("CII-DT-027")]
        public void Holds_For_The_Minimal_Invoice(string id) =>
            Assert.Empty(Check(id, RuleDocuments.Cii()));
    }

    public sealed class Quantities
    {
        [Fact]
        public void Holds_Where_An_Invoiced_Quantity_Carries_A_Unit() =>
            Assert.Empty(Check("CII-DT-033", CiiWith("NetPriceProductTradePrice", "<ram:BasisQuantity unitCode=\"C62\">1</ram:BasisQuantity>")));

        [Fact]
        public void Breaks_Where_A_Quantity_Carries_A_Unit_And_No_Invoiced_Quantity_Does() =>
            Assert.Equal(
                ["$.lines[0]"],
                Check("CII-DT-033", RuleDocuments.Cii().SetAttribute("BilledQuantity", "unitCode", null).With("NetPriceProductTradePrice", "<ram:BasisQuantity unitCode=\"C62\">1</ram:BasisQuantity>")));
    }

    public sealed class TradeTaxes
    {
        [Fact]
        public void Holds_Where_The_Trade_Tax_Is_Vat() =>
            Assert.Empty(Check("CII-DT-037", RuleDocuments.Cii()));

        [Fact]
        public void Breaks_Where_The_Trade_Tax_Is_Another_Tax() =>
            Assert.Equal(["$"], Check("CII-DT-037", RuleDocuments.Cii().Set("ApplicableHeaderTradeSettlement/ApplicableTradeTax/TypeCode", "GST")));

        [Theory]
        [InlineData("CII-DT-041", "<ram:BasisAmount>0</ram:BasisAmount>")]
        [InlineData("CII-DT-054", "<ram:TaxPointDate><udt:DateString format=\"102\">20261101</udt:DateString></ram:TaxPointDate>")]
        [InlineData("CII-DT-058", "<ram:DueDateTypeCode>5</ram:DueDateTypeCode>")]
        public void Breaks_Where_A_Trade_Tax_Of_An_Invoice_Line_Carries_What_Only_The_Header_May(string id, string element) =>
            Assert.Equal(["$.lines[0]"], Check(id, CiiWith("SpecifiedLineTradeSettlement/ApplicableTradeTax", element)));

        [Theory]
        [InlineData("CII-DT-041", "<ram:BasisAmount>0</ram:BasisAmount>")]
        [InlineData("CII-DT-054", "<ram:TaxPointDate><udt:DateString format=\"102\">20261101</udt:DateString></ram:TaxPointDate>")]
        [InlineData("CII-DT-058", "<ram:DueDateTypeCode>5</ram:DueDateTypeCode>")]
        public void Holds_Where_A_Trade_Tax_Of_The_Header_Carries_It(string id, string element) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeSettlement/ApplicableTradeTax", element)));

        [Theory]
        [InlineData("CII-DT-052", "<ram:ExemptionReasonCode>VATEX-EU-79-C</ram:ExemptionReasonCode>")]
        [InlineData("CII-DT-098", "<ram:ExemptionReason>Exempt</ram:ExemptionReason>")]
        public void Breaks_Where_A_Category_Trade_Tax_Carries_An_Exemption_Reason(string id, string element) =>
            Assert.Equal(
                ["$"],
                Check(id, CiiWith("ApplicableHeaderTradeSettlement", $"<ram:SpecifiedTradeAllowanceCharge><ram:CategoryTradeTax><ram:TypeCode>VAT</ram:TypeCode>{element}</ram:CategoryTradeTax></ram:SpecifiedTradeAllowanceCharge>")));

        [Theory]
        [InlineData("CII-DT-052", "<ram:ExemptionReasonCode>VATEX-EU-79-C</ram:ExemptionReasonCode>")]
        [InlineData("CII-DT-098", "<ram:ExemptionReason>Exempt</ram:ExemptionReason>")]
        public void Holds_Where_An_Applicable_Trade_Tax_Carries_An_Exemption_Reason(string id, string element) =>
            Assert.Empty(Check(id, CiiWith("ApplicableHeaderTradeSettlement/ApplicableTradeTax", element)));
    }

    public sealed class Dates
    {
        [Theory]
        [InlineData("20261125")]
        [InlineData(" 20261125\n")]
        [InlineData("20260229")]
        public void Holds_For_A_Date_Written_As_Year_Month_And_Day(string date) =>
            Assert.Empty(Check("CII-DT-097", RuleDocuments.Cii().Set("IssueDateTime/DateTimeString", date)));

        [Theory]
        [InlineData("20261325")]
        [InlineData("20261100")]
        [InlineData("2026-11-25")]
        [InlineData(" 20261125")]
        public void Breaks_For_Anything_Else(string date) =>
            Assert.Equal(["$"], Check("CII-DT-097", RuleDocuments.Cii().Set("IssueDateTime/DateTimeString", date)));

        [Fact]
        public void Holds_For_A_Date_Of_Another_Format() =>
            Assert.Empty(Check("CII-DT-097", RuleDocuments.Cii().Set("IssueDateTime/DateTimeString", "2026-11-25").SetAttribute("IssueDateTime/DateTimeString", "format", "610")));
    }
}
