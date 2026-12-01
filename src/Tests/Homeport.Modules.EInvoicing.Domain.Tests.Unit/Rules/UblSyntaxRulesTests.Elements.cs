// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class UblSyntaxRulesTests
{
    private const string Allowance = "<cac:AllowanceCharge><cbc:ChargeIndicator>false</cbc:ChargeIndicator><cbc:AllowanceChargeReason>A</cbc:AllowanceChargeReason><cbc:Amount currencyID=\"EUR\">0</cbc:Amount></cac:AllowanceCharge>";
    private const string Charge = "<cac:AllowanceCharge><cbc:ChargeIndicator>true</cbc:ChargeIndicator><cbc:AllowanceChargeReason>A</cbc:AllowanceChargeReason><cbc:Amount currencyID=\"EUR\">0</cbc:Amount></cac:AllowanceCharge>";
    private const string Reason = "<cbc:AllowanceChargeReason>B</cbc:AllowanceChargeReason>";
    private const string Attachment = "<cac:AdditionalDocumentReference><cbc:ID>S-1</cbc:ID><cac:Attachment><cbc:EmbeddedDocumentBinaryObject mimeCode=\"application/pdf\" filename=\"a.pdf\">AA==</cbc:EmbeddedDocumentBinaryObject></cac:Attachment></cac:AdditionalDocumentReference>";
    private const string Representative = "<cac:TaxRepresentativeParty><cac:PartyName><cbc:Name>Agent</cbc:Name></cac:PartyName><cac:PartyTaxScheme><cbc:CompanyID>DE111111111</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme></cac:TaxRepresentativeParty>";
    private const string Branch = "<cac:FinancialInstitutionBranch><cbc:ID>BIC1DEFF</cbc:ID></cac:FinancialInstitutionBranch>";

    public sealed class InEveryInvoiceLine
    {
        public static TheoryData<string, string, string, string> Cases { get; } = new()
        {
            { "UBL-SR-34", "InvoiceLine", "<cbc:Note>N</cbc:Note>", "$.lines[0].note" },
            { "UBL-SR-35", "InvoiceLine", "<cac:OrderLineReference><cbc:LineID>1</cbc:LineID></cac:OrderLineReference>", "$.lines[0].purchaseOrderLineReference" },
            { "UBL-SR-36", "InvoiceLine", "<cac:InvoicePeriod><cbc:StartDate>2026-11-01</cbc:StartDate></cac:InvoicePeriod>", "$.lines[0].period" },
            { "UBL-SR-37", "InvoiceLine/Price", "<cac:AllowanceCharge><cbc:ChargeIndicator>false</cbc:ChargeIndicator><cbc:Amount currencyID=\"EUR\">0</cbc:Amount></cac:AllowanceCharge>", "$.lines[0].priceDetails.priceDiscount" },
            { "UBL-SR-50", "InvoiceLine/Item", "<cbc:Description>D</cbc:Description>", "$.lines[0].item.description" },
            { "UBL-SR-52", "InvoiceLine", "<cac:DocumentReference><cbc:ID>O-1</cbc:ID></cac:DocumentReference>", "$.lines[0].objectIdentifier" },
        };

        [Theory]
        [MemberData(nameof(Cases))]
        public void Holds_For_One(string id, string path, string fragment, string expected)
        {
            _ = expected;

            Assert.Empty(Check(id, UblWith(path, fragment)));
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Breaks_For_Two(string id, string path, string fragment, string expected) =>
            Assert.Equal([expected], Check(id, UblWith(path, fragment, times: 2)));
    }

    public sealed class UblSr06
    {
        private const string Preceding = "<cac:InvoiceDocumentReference><cbc:ID>I-0</cbc:ID></cac:InvoiceDocumentReference>";

        [Fact]
        public void Holds_For_One_Preceding_Invoice() => Assert.Empty(Check("UBL-SR-06", UblWith("Invoice", $"<cac:BillingReference>{Preceding}</cac:BillingReference>")));

        [Fact]
        public void Breaks_For_Two_Preceding_Invoices() =>
            Assert.Equal(["$.precedingInvoiceReferences"], Check("UBL-SR-06", UblWith("Invoice", $"<cac:BillingReference>{Preceding}{Preceding}</cac:BillingReference>")));
    }

    public sealed class UblSr07
    {
        [Fact]
        public void Holds_For_A_Preceding_Invoice_With_Its_Number() =>
            Assert.Empty(Check("UBL-SR-07", UblWith("Invoice", "<cac:BillingReference><cac:InvoiceDocumentReference><cbc:ID>I-0</cbc:ID></cac:InvoiceDocumentReference></cac:BillingReference>")));

        [Fact]
        public void Breaks_For_A_Billing_Reference_Without_Preceding_Invoice_Number() =>
            Assert.Equal(
                ["$.precedingInvoiceReferences"],
                Check("UBL-SR-07", UblWith("Invoice", "<cac:BillingReference><cac:SelfBilledInvoiceDocumentReference><cbc:ID>I-0</cbc:ID></cac:SelfBilledInvoiceDocumentReference></cac:BillingReference>")));
    }

    public sealed class UblSr22
    {
        [Fact]
        public void Holds_For_One_Name() => Assert.Empty(Check("UBL-SR-22", UblWith("Invoice", Representative)));

        [Fact]
        public void Breaks_For_Two_Names() =>
            Assert.Equal(["$.sellerTaxRepresentative.name"], Check("UBL-SR-22", UblWith("Invoice", Representative).With("TaxRepresentativeParty", "<cac:PartyName><cbc:Name>Other</cbc:Name></cac:PartyName>")));
    }

    public sealed class UblSr23
    {
        [Fact]
        public void Holds_For_One_Vat_Identifier() => Assert.Empty(Check("UBL-SR-23", UblWith("Invoice", Representative)));

        [Fact]
        public void Breaks_For_Two_Vat_Identifiers() =>
            Assert.Equal(["$.sellerTaxRepresentative.vatIdentifier"], Check("UBL-SR-23", UblWith("Invoice", Representative).With("TaxRepresentativeParty", VatScheme)));
    }

    public sealed class UblSr25
    {
        [Fact]
        public void Holds_For_A_Deliver_To_Party_With_One_Name() =>
            Assert.Empty(Check("UBL-SR-25", UblWith("Delivery", "<cac:DeliveryParty><cac:PartyName><cbc:Name>Site</cbc:Name></cac:PartyName></cac:DeliveryParty>")));

        [Fact]
        public void Breaks_For_A_Deliver_To_Party_Without_Name() =>
            Assert.Equal(["$.deliveryInformation.deliverToPartyName"], Check("UBL-SR-25", UblWith("Delivery", "<cac:DeliveryParty><cac:PartyIdentification><cbc:ID>S-1</cbc:ID></cac:PartyIdentification></cac:DeliveryParty>")));
    }

    public sealed class UblSr26
    {
        [Fact]
        public void Holds_For_One_Remittance_Information() => Assert.Empty(Check("UBL-SR-26", UblWith("PaymentMeans", "<cbc:PaymentID>R-1</cbc:PaymentID>")));

        [Fact]
        public void Breaks_For_Two_Remittance_Informations() =>
            Assert.Equal(["$.paymentInstructions.remittanceInformation"], Check("UBL-SR-26", UblWith("PaymentMeans", "<cbc:PaymentID>R-1</cbc:PaymentID>", times: 2)));
    }

    public sealed class UblSr27
    {
        [Fact]
        public void Holds_For_One_Payment_Means_Code() => Assert.Empty(Check("UBL-SR-27", RuleDocuments.Ubl()));

        [Fact]
        public void Breaks_For_Two_Payment_Means_Codes() =>
            Assert.Equal(["$.paymentInstructions.paymentMeansTypeCode"], Check("UBL-SR-27", UblWith("PaymentMeans", "<cbc:PaymentMeansCode>58</cbc:PaymentMeansCode>")));
    }

    public sealed class UblSr28
    {
        [Fact]
        public void Holds_For_One_Mandate_Reference() => Assert.Empty(Check("UBL-SR-28", UblWith("PaymentMeans", "<cac:PaymentMandate><cbc:ID>M-1</cbc:ID></cac:PaymentMandate>")));

        [Fact]
        public void Breaks_For_Two_Mandate_References() =>
            Assert.Equal(
                ["$.paymentInstructions.directDebit.mandateReferenceIdentifier"],
                Check("UBL-SR-28", UblWith("PaymentMeans", "<cac:PaymentMandate><cbc:ID>M-1</cbc:ID><cbc:ID>M-2</cbc:ID></cac:PaymentMandate>")));
    }

    public sealed class UblSr30
    {
        [Fact]
        public void Holds_For_One_Reason() => Assert.Empty(Check("UBL-SR-30", UblWith("Invoice", Allowance)));

        [Fact]
        public void Breaks_For_Two_Reasons() =>
            Assert.Equal(["$.documentLevelAllowances[0].reason"], Check("UBL-SR-30", UblWith("Invoice", Allowance).With("AllowanceCharge", Reason)));
    }

    public sealed class UblSr31
    {
        [Fact]
        public void Holds_For_One_Reason() => Assert.Empty(Check("UBL-SR-31", UblWith("Invoice", Charge)));

        [Fact]
        public void Breaks_For_Two_Reasons() =>
            Assert.Equal(["$.documentLevelCharges[0].reason"], Check("UBL-SR-31", UblWith("Invoice", Charge).With("AllowanceCharge", Reason)));
    }

    public sealed class UblSr32
    {
        private const string ExemptionReason = "<cbc:TaxExemptionReason>Exempt</cbc:TaxExemptionReason>";

        [Fact]
        public void Holds_For_One_Exemption_Reason() => Assert.Empty(Check("UBL-SR-32", UblWith("TaxSubtotal/TaxCategory", ExemptionReason)));

        [Fact]
        public void Breaks_For_Two_Exemption_Reasons() =>
            Assert.Equal(["$.vatBreakdowns[0].exemptionReason"], Check("UBL-SR-32", UblWith("TaxSubtotal/TaxCategory", ExemptionReason, times: 2)));
    }

    public sealed class UblSr33
    {
        private const string Description = "<cbc:DocumentDescription>Timesheet</cbc:DocumentDescription>";

        [Fact]
        public void Holds_For_One_Description() => Assert.Empty(Check("UBL-SR-33", UblWith("Invoice", Attachment).With("AdditionalDocumentReference", Description)));

        [Fact]
        public void Breaks_For_Two_Descriptions() =>
            Assert.Equal(["$.additionalSupportingDocuments"], Check("UBL-SR-33", UblWith("Invoice", Attachment).With("AdditionalDocumentReference", Description + Description)));
    }

    public sealed class UblSr42
    {
        [Fact]
        public void Holds_For_Two_Party_Tax_Schemes() => Assert.Empty(Check("UBL-SR-42", UblWith("AccountingSupplierParty/Party", OtherScheme)));

        [Fact]
        public void Breaks_For_Three_Party_Tax_Schemes() =>
            Assert.Equal(["$.seller"], Check("UBL-SR-42", UblWith("AccountingSupplierParty/Party", OtherScheme, times: 2)));
    }

    public sealed class UblSr43
    {
        [Fact]
        public void Holds_For_A_Supporting_Document_Without_Type_Code_Or_Scheme() => Assert.Empty(Check("UBL-SR-43", UblWith("Invoice", Attachment)));

        [Fact]
        public void Holds_For_The_Invoiced_Object_With_Its_Scheme() =>
            Assert.Empty(Check("UBL-SR-43", UblWith("Invoice", InvoicedObject).SetAttribute("AdditionalDocumentReference/ID", "schemeID", "AAA")));

        [Fact]
        public void Holds_For_The_Project_Of_A_Credit_Note() =>
            Assert.Empty(Check("UBL-SR-43", RuleDocuments.UblCreditNote().With("CreditNote", "<cac:AdditionalDocumentReference><cbc:ID>P-1</cbc:ID><cbc:DocumentTypeCode>50</cbc:DocumentTypeCode></cac:AdditionalDocumentReference>")));

        [Fact]
        public void Breaks_For_A_Supporting_Document_With_A_Type_Code() =>
            Assert.Equal(["$.additionalSupportingDocuments"], Check("UBL-SR-43", UblWith("Invoice", Attachment).With("AdditionalDocumentReference", "<cbc:DocumentTypeCode>916</cbc:DocumentTypeCode>")));

        [Fact]
        public void Breaks_For_A_Project_Reference_Of_An_Invoice() =>
            Assert.Equal(
                ["$.additionalSupportingDocuments"],
                Check("UBL-SR-43", UblWith("Invoice", "<cac:AdditionalDocumentReference><cbc:ID>P-1</cbc:ID><cbc:DocumentTypeCode>50</cbc:DocumentTypeCode></cac:AdditionalDocumentReference>")));
    }

    public sealed class UblSr48
    {
        [Fact]
        public void Holds_For_One_Line_Vat_Information() => Assert.Empty(Check("UBL-SR-48", RuleDocuments.Ubl()));

        [Fact]
        public void Breaks_For_No_Line_Vat_Information() =>
            Assert.Equal(["$.lines[0].vatInformation"], Check("UBL-SR-48", RuleDocuments.Ubl().Without("Item/ClassifiedTaxCategory")));
    }

    public sealed class UblSr51
    {
        private const string AddressLine = "<cac:AddressLine><cbc:Line>Building 3</cbc:Line></cac:AddressLine>";

        [Fact]
        public void Holds_For_One_Address_Line() => Assert.Empty(Check("UBL-SR-51", UblWith("AccountingSupplierParty/Party/PostalAddress", AddressLine)));

        [Fact]
        public void Breaks_For_Two_Address_Lines() =>
            Assert.Equal(["$.seller"], Check("UBL-SR-51", UblWith("AccountingSupplierParty/Party/PostalAddress", AddressLine, times: 2)));
    }

    public sealed class UblSr53
    {
        [Fact]
        public void Holds_For_A_Tax_Scheme_With_A_Company_Identifier() => Assert.Empty(Check("UBL-SR-53", RuleDocuments.Ubl()));

        [Fact]
        public void Breaks_For_A_Tax_Scheme_Without_A_Company_Identifier() =>
            Assert.Equal(["$.buyer"], Check("UBL-SR-53", UblWith("AccountingCustomerParty/Party", "<cac:PartyTaxScheme><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>")));
    }

    public sealed class UblSr58
    {
        [Fact]
        public void Holds_For_A_Branch_With_Its_Identifier() => Assert.Empty(Check("UBL-SR-58", UblWith("PayeeFinancialAccount", Branch)));

        [Fact]
        public void Breaks_For_A_Branch_Without_Identifier() =>
            Assert.Equal(["$.paymentInstructions.creditTransfers"], Check("UBL-SR-58", UblWith("PayeeFinancialAccount", "<cac:FinancialInstitutionBranch><cbc:Name>Bank</cbc:Name></cac:FinancialInstitutionBranch>")));
    }

    public sealed class UblDt01
    {
        [Fact]
        public void Holds_For_Two_Fraction_Digits() => Assert.Empty(Check("UBL-DT-01", RuleDocuments.Ubl().Set("LegalMonetaryTotal/PayableAmount", "1.50")));

        [Fact]
        public void Holds_For_A_Price_Amount_With_More_Fraction_Digits() => Assert.Empty(Check("UBL-DT-01", RuleDocuments.Ubl().Set("Price/PriceAmount", "1.2345")));

        [Fact]
        public void Breaks_For_Three_Fraction_Digits() => Assert.Equal(["$"], Check("UBL-DT-01", RuleDocuments.Ubl().Set("LegalMonetaryTotal/PayableAmount", "1.505")));

        [Fact]
        public void Breaks_At_The_Invoice_Line_Of_The_Amount() => Assert.Equal(["$.lines[0]"], Check("UBL-DT-01", RuleDocuments.Ubl().Set("InvoiceLine/LineExtensionAmount", "0.001")));
    }

    public sealed class UblDt06
    {
        [Fact]
        public void Holds_For_A_Binary_Object_With_Its_Mime_Code() => Assert.Empty(Check("UBL-DT-06", UblWith("Invoice", Attachment)));

        [Fact]
        public void Breaks_For_A_Binary_Object_Without_Mime_Code() =>
            Assert.Equal(["$.additionalSupportingDocuments"], Check("UBL-DT-06", UblWith("Invoice", Attachment).SetAttribute("Attachment/EmbeddedDocumentBinaryObject", "mimeCode", null)));
    }

    public sealed class UblDt07
    {
        [Fact]
        public void Holds_For_A_Binary_Object_With_Its_File_Name() => Assert.Empty(Check("UBL-DT-07", UblWith("Invoice", Attachment)));

        [Fact]
        public void Breaks_For_A_Binary_Object_Without_File_Name() =>
            Assert.Equal(["$.additionalSupportingDocuments"], Check("UBL-DT-07", UblWith("Invoice", Attachment).SetAttribute("Attachment/EmbeddedDocumentBinaryObject", "filename", null)));
    }
}
