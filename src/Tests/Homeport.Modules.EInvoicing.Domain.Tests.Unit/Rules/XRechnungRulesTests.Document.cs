// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class XRechnungRulesTests
{
    private const string UblAttachment = "<cac:AdditionalDocumentReference><cbc:ID>A</cbc:ID><cac:Attachment><cbc:EmbeddedDocumentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</cbc:EmbeddedDocumentBinaryObject></cac:Attachment></cac:AdditionalDocumentReference>";
    private const string CiiAttachment = "<ram:AdditionalReferencedDocument><ram:IssuerAssignedID>A</ram:IssuerAssignedID><ram:TypeCode>916</ram:TypeCode><ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</ram:AttachmentBinaryObject></ram:AdditionalReferencedDocument>";

    public sealed class BrDe1
    {
        [Fact]
        public void Holds_For_An_Invoice_With_Payment_Means() => Assert.Empty(XRechnungRules.BrDe1(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_Payment_Means() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe1(RuleDocuments.Ubl().Without("PaymentMeans").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_Payment_Means() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe1(RuleDocuments.Cii().Without("SpecifiedTradeSettlementPaymentMeans").Input()));
    }

    public sealed class BrDe14
    {
        [Fact]
        public void Holds_For_A_Breakdown_With_A_Rate() => Assert.Empty(XRechnungRules.BrDe14(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Without_A_Rate() =>
            Assert.Equal(["$.vatBreakdowns[0].rate"], XRechnungRules.BrDe14(RuleDocuments.Ubl().Without("TaxSubtotal/TaxCategory/Percent").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_With_A_Blank_Rate() =>
            Assert.Equal(["$.vatBreakdowns[0].rate"], XRechnungRules.BrDe14(RuleDocuments.Cii().Set("ApplicableHeaderTradeSettlement/ApplicableTradeTax/RateApplicablePercent", " ").Input()));
    }

    public sealed class BrDe15
    {
        [Fact]
        public void Holds_For_An_Invoice_With_A_Buyer_Reference() => Assert.Empty(XRechnungRules.BrDe15(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Blank_Ubl_Buyer_Reference() =>
            Assert.Equal(["$.buyerReference"], XRechnungRules.BrDe15(RuleDocuments.Ubl().Set("Invoice/BuyerReference", " ").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Buyer_Reference() =>
            Assert.Equal(["$.buyerReference"], XRechnungRules.BrDe15(RuleDocuments.Cii().Without("BuyerReference").Input()));
    }

    public sealed class BrDe16
    {
        [Fact]
        public void Holds_For_A_Seller_With_A_Vat_Identifier() => Assert.Empty(XRechnungRules.BrDe16(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Ubl_Invoice_Without_A_Taxed_Category() =>
            Assert.Empty(XRechnungRules.BrDe16(RuleDocuments.Ubl().Without("PartyTaxScheme").Set("ClassifiedTaxCategory/ID", "O").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Without_A_Tax_Identifier() =>
            Assert.Equal(["$.seller.vatIdentifier"], XRechnungRules.BrDe16(RuleDocuments.Ubl().Without("PartyTaxScheme").Input()));

        [Fact]
        public void Holds_For_A_Cii_Tax_Registration_Of_The_Scheme_FC() =>
            Assert.Empty(XRechnungRules.BrDe16(RuleDocuments.Cii().SetAttribute("SpecifiedTaxRegistration/ID", "schemeID", "FC").Input()));

        [Fact]
        public void Holds_For_A_Cii_Tax_Representative() =>
            Assert.Empty(XRechnungRules.BrDe16(RuleDocuments.Cii().Without("SpecifiedTaxRegistration").With("ApplicableHeaderTradeAgreement", "<ram:SellerTaxRepresentativeTradeParty><ram:Name>Representative</ram:Name></ram:SellerTaxRepresentativeTradeParty>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Tax_Registration_Of_Another_Scheme() =>
            Assert.Equal(["$.seller.vatIdentifier"], XRechnungRules.BrDe16(RuleDocuments.Cii().SetAttribute("SpecifiedTaxRegistration/ID", "schemeID", "XX").Input()));
    }

    public sealed class BrDe17
    {
        [Fact]
        public void Holds_For_A_Commercial_Invoice() => Assert.Empty(XRechnungRules.BrDe17(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Credit_Note() => Assert.Empty(XRechnungRules.BrDe17(RuleDocuments.UblCreditNote().Set("CreditNoteTypeCode", " 381 ").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Prepayment_Invoice() =>
            Assert.Equal(["$.typeCode"], XRechnungRules.BrDe17(RuleDocuments.Ubl().Set("InvoiceTypeCode", "386").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Prepayment_Invoice() =>
            Assert.Equal(["$.typeCode"], XRechnungRules.BrDe17(RuleDocuments.Cii().Set("ExchangedDocument/TypeCode", "386").Input()));
    }

    public sealed class BrDe18
    {
        private static string UblTerms(string note) => $"<cac:PaymentTerms><cbc:Note>{note}</cbc:Note></cac:PaymentTerms>";

        [Fact]
        public void Holds_For_Payment_Terms_Without_Cash_Discount() =>
            Assert.Empty(XRechnungRules.BrDe18(RuleDocuments.Ubl().With("Invoice", UblTerms("Payable within 30 days")).Input()));

        [Fact]
        public void Holds_For_A_Cash_Discount_Line_Ended_By_A_Line_Break() =>
            Assert.Empty(XRechnungRules.BrDe18(RuleDocuments.Ubl().With("Invoice", UblTerms("#SKONTO#TAGE=14#PROZENT=2.00#BASISBETRAG=100.00#\n")).Input()));

        [Fact]
        public void Breaks_For_A_Cash_Discount_Line_In_Lower_Case() =>
            Assert.Equal(["$.paymentTerms"], XRechnungRules.BrDe18(RuleDocuments.Ubl().With("Invoice", UblTerms("#skonto#TAGE=14#PROZENT=2.00#\n")).Input()));

        [Fact]
        public void Breaks_For_A_Cash_Discount_Line_Without_A_Line_Break_After_It() =>
            Assert.Equal(["$.paymentTerms"], XRechnungRules.BrDe18(RuleDocuments.Ubl().With("Invoice", UblTerms("#SKONTO#TAGE=14#PROZENT=2.00#")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Percentage_Without_Two_Decimals() =>
            Assert.Equal(["$.paymentTerms"], XRechnungRules.BrDe18(RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement", "<ram:SpecifiedTradePaymentTerms><ram:Description>#SKONTO#TAGE=7#PROZENT=3#\n</ram:Description></ram:SpecifiedTradePaymentTerms>").Input()));
    }

    public sealed class BrDe21
    {
        [Fact]
        public void Holds_For_XRechnung_3_0() => Assert.Empty(XRechnungRules.BrDe21(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_XRechnung_Extension_3_0() =>
            Assert.Empty(XRechnungRules.BrDe21(RuleDocuments.Cii().Set("GuidelineSpecifiedDocumentContextParameter/ID", "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#conformant#urn:xeinkauf.de:kosit:extension:xrechnung_3.0").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Of_EN_16931() =>
            Assert.Equal(["$.processControl.specificationIdentifier"], XRechnungRules.BrDe21(RuleDocuments.Ubl().Set("CustomizationID", "urn:cen.eu:en16931:2017").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Of_XRechnung_2_3() =>
            Assert.Equal(["$.processControl.specificationIdentifier"], XRechnungRules.BrDe21(RuleDocuments.Cii().Set("GuidelineSpecifiedDocumentContextParameter/ID", "urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_2.3").Input()));
    }

    public sealed class BrDe22
    {
        [Fact]
        public void Holds_For_Attachments_With_Different_File_Names() =>
            Assert.Empty(XRechnungRules.BrDe22(RuleDocuments.Ubl().With("Invoice", UblAttachment + UblAttachment.Replace("a.pdf", "b.pdf", StringComparison.Ordinal)).Input()));

        [Fact]
        public void Breaks_For_Ubl_Attachments_With_The_Same_File_Name() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrDe22(RuleDocuments.Ubl().With("Invoice", UblAttachment + UblAttachment).Input()));

        [Fact]
        public void Breaks_For_Cii_Attachments_With_The_Same_File_Name() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrDe22(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment + CiiAttachment).Input()));
    }

    public sealed class BrDe26
    {
        [Fact]
        public void Holds_For_A_Corrected_Invoice_With_A_Preceding_Invoice() =>
            Assert.Empty(XRechnungRules.BrDe26(RuleDocuments.Ubl().Set("InvoiceTypeCode", "384").With("Invoice", "<cac:BillingReference><cac:InvoiceDocumentReference><cbc:ID>R-0</cbc:ID></cac:InvoiceDocumentReference></cac:BillingReference>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Corrected_Invoice_Without_A_Preceding_Invoice() =>
            Assert.Equal(["$.precedingInvoiceReferences"], XRechnungRules.BrDe26(RuleDocuments.Ubl().Set("InvoiceTypeCode", "384").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Corrected_Invoice_Written_With_Spaces() =>
            Assert.Equal(["$.precedingInvoiceReferences"], XRechnungRules.BrDe26(RuleDocuments.Cii().Set("ExchangedDocument/TypeCode", " 384 ").Input()));
    }

    public sealed class BrDeTmp32
    {
        private const string Path = "$.deliveryInformation.actualDeliveryDate";

        [Fact]
        public void Holds_For_An_Actual_Delivery_Date() => Assert.Empty(XRechnungRules.BrDeTmp32(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Period_In_Every_Ubl_Line() =>
            Assert.Empty(XRechnungRules.BrDeTmp32(RuleDocuments.Ubl().Without("Delivery").With("InvoiceLine", "<cac:InvoicePeriod><cbc:StartDate>2026-11-01</cbc:StartDate></cac:InvoicePeriod>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Date() => Assert.Equal([Path], XRechnungRules.BrDeTmp32(RuleDocuments.Ubl().Without("Delivery").Input()));

        [Fact]
        public void Holds_For_A_Cii_Invoicing_Period() =>
            Assert.Empty(XRechnungRules.BrDeTmp32(RuleDocuments.Cii().Without("ActualDeliverySupplyChainEvent").With("ApplicableHeaderTradeSettlement", "<ram:BillingSpecifiedPeriod><ram:StartDateTime><udt:DateTimeString format=\"102\">20261101</udt:DateTimeString></ram:StartDateTime></ram:BillingSpecifiedPeriod>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Date() =>
            Assert.Equal([Path], XRechnungRules.BrDeTmp32(RuleDocuments.Cii().Without("ActualDeliverySupplyChainEvent").Input()));
    }

    public sealed class BrTmp2
    {
        private static string UblReference(string uri) =>
            $"<cac:AdditionalDocumentReference><cbc:ID>A</cbc:ID><cac:Attachment><cac:ExternalReference><cbc:URI>{uri}</cbc:URI></cac:ExternalReference></cac:Attachment></cac:AdditionalDocumentReference>";

        private static string CiiReference(string typeCode, string uri) =>
            $"<ram:AdditionalReferencedDocument><ram:IssuerAssignedID>A</ram:IssuerAssignedID><ram:URIID>{uri}</ram:URIID><ram:TypeCode>{typeCode}</ram:TypeCode></ram:AdditionalReferencedDocument>";

        [Fact]
        public void Holds_For_An_Absolute_Url() => Assert.Empty(XRechnungRules.BrTmp2(RuleDocuments.Ubl().With("Invoice", UblReference("https://seller.example/a.pdf")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Url_Without_A_Scheme() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrTmp2(RuleDocuments.Ubl().With("Invoice", UblReference("seller.example/a.pdf")).Input()));

        [Fact]
        public void Holds_For_A_Cii_Document_Of_Another_Type() =>
            Assert.Empty(XRechnungRules.BrTmp2(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiReference("50", "seller.example")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Supporting_Document_With_A_Url_Without_A_Scheme() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrTmp2(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiReference("916", "seller.example")).Input()));
    }

    public sealed class BrTmp3
    {
        private static string GrossPrice(string quantity) =>
            $"<ram:GrossPriceProductTradePrice><ram:ChargeAmount>0</ram:ChargeAmount><ram:BasisQuantity unitCode=\"C62\">{quantity}</ram:BasisQuantity></ram:GrossPriceProductTradePrice>";

        private const string NetBasis = "<ram:BasisQuantity unitCode=\"C62\">1</ram:BasisQuantity>";

        [Fact]
        public void Holds_For_Equal_Base_Quantities() =>
            Assert.Empty(XRechnungRules.BrTmp3(RuleDocuments.Cii().With("SpecifiedLineTradeAgreement", GrossPrice("1")).With("NetPriceProductTradePrice", NetBasis).Input()));

        [Fact]
        public void Holds_For_Only_A_Net_Base_Quantity() => Assert.Empty(XRechnungRules.BrTmp3(RuleDocuments.Cii().With("NetPriceProductTradePrice", NetBasis).Input()));

        [Fact]
        public void Breaks_For_Different_Base_Quantities() =>
            Assert.Equal(["$.lines[0].priceDetails.baseQuantity"], XRechnungRules.BrTmp3(RuleDocuments.Cii().With("SpecifiedLineTradeAgreement", GrossPrice("2")).With("NetPriceProductTradePrice", NetBasis).Input()));

        [Fact]
        public void Breaks_For_Different_Units() =>
            Assert.Equal(["$.lines[0].priceDetails.baseQuantity"], XRechnungRules.BrTmp3(RuleDocuments.Cii().With("SpecifiedLineTradeAgreement", GrossPrice("1").Replace("C62", "KGM", StringComparison.Ordinal)).With("NetPriceProductTradePrice", NetBasis).Input()));
    }

    public sealed class BrTmp4
    {
        [Fact]
        public void Holds_For_One_Description() =>
            Assert.Empty(XRechnungRules.BrTmp4(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment).With("AdditionalReferencedDocument", "<ram:Name>Timesheet</ram:Name>").Input()));

        [Fact]
        public void Breaks_For_Two_Descriptions() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrTmp4(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment).With("AdditionalReferencedDocument", "<ram:Name>Timesheet</ram:Name><ram:Name>Hours</ram:Name>").Input()));
    }

    public sealed class BrTmp5
    {
        [Fact]
        public void Holds_For_One_Attached_Document() => Assert.Empty(XRechnungRules.BrTmp5(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment).Input()));

        [Fact]
        public void Breaks_For_Two_Attached_Documents() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrTmp5(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment).With("AdditionalReferencedDocument", "<ram:AttachmentBinaryObject mimeCode=\"application/pdf\" filename=\"b.pdf\">AA==</ram:AttachmentBinaryObject>").Input()));
    }

    public sealed class BrTmp6
    {
        [Fact]
        public void Holds_For_Dates_Without_A_Timezone() => Assert.Empty(XRechnungRules.BrTmp6(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_An_Issue_Date_With_A_Timezone() =>
            Assert.Equal(["$"], XRechnungRules.BrTmp6(RuleDocuments.Ubl().Set("Invoice/IssueDate", "2026-11-25+01:00").Input()));

        [Fact]
        public void Breaks_For_A_Line_Date_In_UTC() =>
            Assert.Equal(["$.lines[0]"], XRechnungRules.BrTmp6(RuleDocuments.Ubl().With("InvoiceLine", "<cac:InvoicePeriod><cbc:StartDate>2026-11-01Z</cbc:StartDate></cac:InvoicePeriod>").Input()));
    }

    public sealed class BrTmp7
    {
        [Fact]
        public void Holds_For_Dates_In_Format_102() => Assert.Empty(XRechnungRules.BrTmp7(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_Another_Format() =>
            Assert.Equal(["$"], XRechnungRules.BrTmp7(RuleDocuments.Cii().SetAttribute("IssueDateTime/DateTimeString", "format", "610").Input()));

        [Fact]
        public void Breaks_For_A_Date_Of_Seven_Digits() =>
            Assert.Equal(["$"], XRechnungRules.BrTmp7(RuleDocuments.Cii().Set("IssueDateTime/DateTimeString", "2026112").Input()));
    }
}
