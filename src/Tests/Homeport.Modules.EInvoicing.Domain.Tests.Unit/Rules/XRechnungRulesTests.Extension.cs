// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class XRechnungRulesTests
{
    private const string ThirdPartyPayment = "<cac:PrepaidPayment><cbc:ID>Voucher</cbc:ID><cbc:PaidAmount currencyID=\"EUR\">0.50</cbc:PaidAmount><cbc:InstructionID>Paid by the insurer</cbc:InstructionID></cac:PrepaidPayment>";

    private static string SubInvoiceLine(string amount, string item = "<cac:Item><cbc:Name>Part</cbc:Name><cac:ClassifiedTaxCategory><cbc:ID>S</cbc:ID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:ClassifiedTaxCategory></cac:Item>") =>
        $"<cac:SubInvoiceLine><cbc:ID>1.1</cbc:ID><cbc:LineExtensionAmount currencyID=\"EUR\">{amount}</cbc:LineExtensionAmount>{item}</cac:SubInvoiceLine>";

    public sealed class BrDex01
    {
        [Fact]
        public void Holds_For_An_Attachment_Of_Xml() =>
            Assert.Empty(XRechnungRules.BrDex01(RuleDocuments.Ubl().With("Invoice", UblAttachment.Replace("application/pdf", "application/xml", StringComparison.Ordinal)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Attachment_Of_Another_Type() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrDex01(RuleDocuments.Ubl().With("Invoice", UblAttachment.Replace("application/pdf", "application/zip", StringComparison.Ordinal)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Attachment_Of_Another_Type() =>
            Assert.Equal(["$.additionalSupportingDocuments"], XRechnungRules.BrDex01(RuleDocuments.Cii().With("ApplicableHeaderTradeAgreement", CiiAttachment.Replace("application/pdf", "text/plain", StringComparison.Ordinal)).Input()));
    }

    public sealed class BrDex02
    {
        [Fact]
        public void Holds_For_A_Line_That_Sums_Its_Sub_Invoice_Lines() => Assert.Empty(XRechnungRules.BrDex02(RuleDocuments.Ubl().With("InvoiceLine", SubInvoiceLine("0.00")).Input()));

        [Fact]
        public void Breaks_For_A_Line_That_Does_Not_Sum_Its_Sub_Invoice_Lines() =>
            Assert.Equal(["$.lines"], XRechnungRules.BrDex02(RuleDocuments.Ubl().With("InvoiceLine", SubInvoiceLine("1.00")).Input()));

        [Fact]
        public void Breaks_For_A_Sub_Invoice_Line_That_Does_Not_Sum_Its_Own() =>
            Assert.Equal(["$.lines"], XRechnungRules.BrDex02(RuleDocuments.Ubl().With("InvoiceLine", SubInvoiceLine("0.00")).With("SubInvoiceLine", SubInvoiceLine("1.00")).Input()));

        [Fact]
        public void Holds_For_A_Credit_Note() => Assert.Empty(XRechnungRules.BrDex02(RuleDocuments.UblCreditNote().With("CreditNoteLine", SubInvoiceLine("1.00")).Input()));
    }

    public sealed class BrDex03
    {
        [Fact]
        public void Holds_For_A_Sub_Invoice_Line_With_Its_Vat_Information() => Assert.Empty(XRechnungRules.BrDex03(RuleDocuments.Ubl().With("InvoiceLine", SubInvoiceLine("0.00")).Input()));

        [Fact]
        public void Breaks_For_A_Sub_Invoice_Line_Without_Vat_Information() =>
            Assert.Equal(["$.lines"], XRechnungRules.BrDex03(RuleDocuments.Ubl().With("InvoiceLine", SubInvoiceLine("0.00", "<cac:Item><cbc:Name>Part</cbc:Name></cac:Item>")).Input()));
    }

    public sealed class BrDex04
    {
        private static string UblIdentifier(string scheme) => $"<cac:PartyIdentification><cbc:ID schemeID=\"{scheme}\">1</cbc:ID></cac:PartyIdentification>";

        [Fact]
        public void Holds_For_A_Scheme_Of_XRechnung_Extension() =>
            Assert.Empty(XRechnungRules.BrDex04(RuleDocuments.Ubl().With("AccountingCustomerParty/Party", UblIdentifier("XR01")).Input()));

        [Fact]
        public void Holds_For_A_Sepa_Identifier_Of_The_Seller() =>
            Assert.Empty(XRechnungRules.BrDex04(RuleDocuments.Ubl().With("AccountingSupplierParty/Party", UblIdentifier("SEPA")).Input()));

        [Fact]
        public void Holds_For_A_Blank_Scheme_As_The_Joined_List_Finds_It() =>
            Assert.Empty(XRechnungRules.BrDex04(RuleDocuments.Ubl().With("AccountingCustomerParty/Party", UblIdentifier(" ")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Sepa_Identifier_Of_The_Buyer() =>
            Assert.Equal(["$.buyer"], XRechnungRules.BrDex04(RuleDocuments.Ubl().With("AccountingCustomerParty/Party", UblIdentifier("SEPA")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.buyer"], XRechnungRules.BrDex04(RuleDocuments.Cii().With("BuyerTradeParty", "<ram:GlobalID schemeID=\"XX99\">1</ram:GlobalID>").Input()));
    }

    public sealed class BrDex05
    {
        [Fact]
        public void Holds_For_A_Scheme_Of_XRechnung_Extension() =>
            Assert.Empty(XRechnungRules.BrDex05(RuleDocuments.Ubl().With("AccountingSupplierParty/Party/PartyLegalEntity", "<cbc:CompanyID schemeID=\"XR02\">HRB 1</cbc:CompanyID>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Scheme_Of_No_List() =>
            Assert.Equal(["$.seller"], XRechnungRules.BrDex05(RuleDocuments.Ubl().With("AccountingSupplierParty/Party/PartyLegalEntity", "<cbc:CompanyID schemeID=\"ZZ\">HRB 1</cbc:CompanyID>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.seller"], XRechnungRules.BrDex05(RuleDocuments.Cii().With("SellerTradeParty", "<ram:SpecifiedLegalOrganization><ram:ID schemeID=\"ZZ\">HRB 1</ram:ID></ram:SpecifiedLegalOrganization>").Input()));
    }

    public sealed class BrDex06
    {
        [Fact]
        public void Holds_For_A_Scheme_Of_XRechnung_Extension() =>
            Assert.Empty(XRechnungRules.BrDex06(RuleDocuments.Ubl().With("InvoiceLine/Item", "<cac:StandardItemIdentification><cbc:ID schemeID=\"XR03\">1</cbc:ID></cac:StandardItemIdentification>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Scheme_Of_No_List() =>
            Assert.Equal(["$.lines[0]"], XRechnungRules.BrDex06(RuleDocuments.Ubl().With("InvoiceLine/Item", "<cac:StandardItemIdentification><cbc:ID schemeID=\"ZZ\">1</cbc:ID></cac:StandardItemIdentification>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.lines[0]"], XRechnungRules.BrDex06(RuleDocuments.Cii().With("SpecifiedTradeProduct", "<ram:GlobalID schemeID=\"ZZ\">1</ram:GlobalID>").Input()));
    }

    public sealed class BrDex07
    {
        [Fact]
        public void Holds_For_A_Scheme_Of_XRechnung_Extension() =>
            Assert.Empty(XRechnungRules.BrDex07(RuleDocuments.Ubl().With("AccountingSupplierParty/Party", "<cbc:EndpointID schemeID=\"XR01\">seller</cbc:EndpointID>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Scheme_Of_No_List() =>
            Assert.Equal(["$.seller"], XRechnungRules.BrDex07(RuleDocuments.Ubl().With("AccountingSupplierParty/Party", "<cbc:EndpointID schemeID=\"ZZ\">seller</cbc:EndpointID>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.seller"], XRechnungRules.BrDex07(RuleDocuments.Cii().With("SellerTradeParty", "<ram:URIUniversalCommunication><ram:URIID schemeID=\"ZZ\">seller</ram:URIID></ram:URIUniversalCommunication>").Input()));
    }

    public sealed class BrDex08
    {
        [Fact]
        public void Holds_For_A_Scheme_Of_ISO_6523() =>
            Assert.Empty(XRechnungRules.BrDex08(RuleDocuments.Ubl().With("Delivery", "<cac:DeliveryLocation><cbc:ID schemeID=\"0088\">4000001000005</cbc:ID></cac:DeliveryLocation>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Scheme_Of_No_List() =>
            Assert.Equal(["$.deliveryInformation"], XRechnungRules.BrDex08(RuleDocuments.Ubl().With("Delivery", "<cac:DeliveryLocation><cbc:ID schemeID=\"ZZ\">1</cbc:ID></cac:DeliveryLocation>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.deliveryInformation"], XRechnungRules.BrDex08(RuleDocuments.Cii().With("ApplicableHeaderTradeDelivery", "<ram:ShipToTradeParty><ram:GlobalID schemeID=\"ZZ\">1</ram:GlobalID></ram:ShipToTradeParty>").Input()));
    }

    public sealed class BrDex09
    {
        [Fact]
        public void Holds_For_An_Amount_Due_Less_The_Third_Party_Payments() =>
            Assert.Empty(XRechnungRules.BrDex09(RuleDocuments.Ubl().Set("LegalMonetaryTotal/PayableAmount", "0.50").With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_An_Amount_Due_Other_Than_The_Total() =>
            Assert.Equal(["$.documentTotals.amountDueForPayment"], XRechnungRules.BrDex09(RuleDocuments.Ubl().Set("LegalMonetaryTotal/PayableAmount", "0.50").Input()));
    }

    public sealed class BrDex10
    {
        [Fact]
        public void Holds_For_A_Payment_With_Its_Type() => Assert.Empty(XRechnungRules.BrDex10(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_A_Payment_Without_Its_Type() =>
            Assert.Equal(["$"], XRechnungRules.BrDex10(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Without("PrepaidPayment/ID").Input()));
    }

    public sealed class BrDex11
    {
        [Fact]
        public void Holds_For_A_Payment_With_Its_Amount() => Assert.Empty(XRechnungRules.BrDex11(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_A_Payment_With_A_Blank_Amount() =>
            Assert.Equal(["$"], XRechnungRules.BrDex11(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Set("PrepaidPayment/PaidAmount", " ").Input()));
    }

    public sealed class BrDex12
    {
        [Fact]
        public void Holds_For_A_Payment_With_Its_Description() => Assert.Empty(XRechnungRules.BrDex12(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_A_Payment_Without_Its_Description() =>
            Assert.Equal(["$"], XRechnungRules.BrDex12(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Without("PrepaidPayment/InstructionID").Input()));
    }

    public sealed class BrDex13
    {
        [Fact]
        public void Holds_For_An_Amount_Of_Two_Decimals() => Assert.Empty(XRechnungRules.BrDex13(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_An_Amount_Of_Three_Decimals() =>
            Assert.Equal(["$"], XRechnungRules.BrDex13(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Set("PrepaidPayment/PaidAmount", "0.501").Input()));
    }

    public sealed class BrDex14
    {
        [Fact]
        public void Holds_For_An_Amount_In_The_Invoice_Currency() => Assert.Empty(XRechnungRules.BrDex14(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).Input()));

        [Fact]
        public void Breaks_For_An_Amount_In_Another_Currency() =>
            Assert.Equal(["$"], XRechnungRules.BrDex14(RuleDocuments.Ubl().With("Invoice", ThirdPartyPayment).SetAttribute("PrepaidPayment/PaidAmount", "currencyID", "USD").Input()));
    }

    public sealed class BrDex15
    {
        [Fact]
        public void Holds_Without_A_Parent_Line() => Assert.Empty(XRechnungRules.BrDex15(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_Every_Line_Once_A_Line_Names_A_Parent() =>
            Assert.Equal(["$.lines[0]"], XRechnungRules.BrDex15(RuleDocuments.Cii().With("AssociatedDocumentLineDocument", "<ram:ParentLineID>1</ram:ParentLineID>").Input()));
    }
}
