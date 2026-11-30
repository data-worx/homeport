// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class XRechnungRulesTests
{
    private const string ValidIban = "DE02120300000000202051";
    private const string WrongCheckDigits = "DE03120300000000202051";
    private const string UblCard = "<cac:CardAccount><cbc:PrimaryAccountNumberID>1234</cbc:PrimaryAccountNumberID><cbc:NetworkID>VISA</cbc:NetworkID></cac:CardAccount>";
    private const string CiiMandate = "<ram:SpecifiedTradePaymentTerms><ram:DirectDebitMandateID>M-1</ram:DirectDebitMandateID></ram:SpecifiedTradePaymentTerms>";
    private const string CiiCreditor = "<ram:CreditorReferenceID>DE98ZZZ09999999999</ram:CreditorReferenceID>";

    /// <summary>The minimal UBL invoice paid by a SEPA direct debit from <paramref name="iban"/>, without a creditor identifier.</summary>
    private static XElement UblDirectDebit(string iban = ValidIban) => RuleDocuments.Ubl().Without("PaymentMeans").With(
        "Invoice",
        $"<cac:PaymentMeans><cbc:PaymentMeansCode>59</cbc:PaymentMeansCode><cac:PaymentMandate><cbc:ID>M-1</cbc:ID><cac:PayerFinancialAccount><cbc:ID>{iban}</cbc:ID></cac:PayerFinancialAccount></cac:PaymentMandate></cac:PaymentMeans>");

    /// <summary>The minimal CII invoice paid by a SEPA direct debit from <paramref name="iban"/>, without a mandate or creditor identifier.</summary>
    private static XElement CiiDirectDebit(string iban = ValidIban) => RuleDocuments.Cii().Without("SpecifiedTradeSettlementPaymentMeans").With(
        "ApplicableHeaderTradeSettlement",
        $"<ram:SpecifiedTradeSettlementPaymentMeans><ram:TypeCode>59</ram:TypeCode><ram:PayerPartyDebtorFinancialAccount><ram:IBANID>{iban}</ram:IBANID></ram:PayerPartyDebtorFinancialAccount></ram:SpecifiedTradeSettlementPaymentMeans>");

    public sealed class BrDe19
    {
        [Fact]
        public void Holds_For_A_Correct_Iban() => Assert.Empty(XRechnungRules.BrDe19(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_An_Iban_Written_In_Groups() => Assert.Empty(XRechnungRules.BrDe19(RuleDocuments.Cii().Set("IBANID", "DE02 1203 0000 0000 2020 51").Input()));

        [Fact]
        public void Holds_For_A_Credit_Transfer_Other_Than_Sepa() =>
            Assert.Empty(XRechnungRules.BrDe19(RuleDocuments.Ubl().Set("PaymentMeansCode", "30").Set("PayeeFinancialAccount/ID", "123456").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Iban_With_Wrong_Check_Digits() =>
            Assert.Equal(["$.paymentInstructions.creditTransfers"], XRechnungRules.BrDe19(RuleDocuments.Ubl().Set("PayeeFinancialAccount/ID", WrongCheckDigits).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Account_Number_That_Is_No_Iban() =>
            Assert.Equal(["$.paymentInstructions.creditTransfers"], XRechnungRules.BrDe19(RuleDocuments.Cii().Set("IBANID", "1234567890").Input()));
    }

    public sealed class BrDe20
    {
        [Fact]
        public void Holds_For_A_Correct_Iban() => Assert.Empty(XRechnungRules.BrDe20(UblDirectDebit().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Iban_With_Wrong_Check_Digits() =>
            Assert.Equal(["$.paymentInstructions.directDebit.debitedAccountIdentifier"], XRechnungRules.BrDe20(UblDirectDebit(WrongCheckDigits).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Iban_With_Wrong_Check_Digits() =>
            Assert.Equal(["$.paymentInstructions.directDebit.debitedAccountIdentifier"], XRechnungRules.BrDe20(CiiDirectDebit(WrongCheckDigits).Input()));
    }

    public sealed class BrDe23A
    {
        [Fact]
        public void Holds_For_A_Credit_Transfer_With_An_Account() => Assert.Empty(XRechnungRules.BrDe23A(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Credit_Transfer_Without_An_Account() =>
            Assert.Equal(["$.paymentInstructions.creditTransfers"], XRechnungRules.BrDe23A(RuleDocuments.Ubl().Without("PayeeFinancialAccount").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Credit_Transfer_Without_An_Account() =>
            Assert.Equal(["$.paymentInstructions.creditTransfers"], XRechnungRules.BrDe23A(RuleDocuments.Cii().Without("PayeePartyCreditorFinancialAccount").Input()));
    }

    public sealed class BrDe23B
    {
        [Fact]
        public void Holds_For_A_Credit_Transfer_Alone() => Assert.Empty(XRechnungRules.BrDe23B(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Credit_Transfer_With_A_Card() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe23B(RuleDocuments.Ubl().With("PaymentMeans", UblCard).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Credit_Transfer_With_A_Creditor_Identifier_In_The_Header() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe23B(RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement", CiiCreditor).Input()));
    }

    public sealed class BrDe24A
    {
        [Fact]
        public void Holds_For_A_Card_Payment_With_A_Card() =>
            Assert.Empty(XRechnungRules.BrDe24A(RuleDocuments.Ubl().Set("PaymentMeansCode", "48").With("PaymentMeans", UblCard).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Card_Payment_Without_A_Card() =>
            Assert.Equal(["$.paymentInstructions.paymentCard"], XRechnungRules.BrDe24A(RuleDocuments.Ubl().Set("PaymentMeansCode", "48").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Card_Payment_Without_A_Card() =>
            Assert.Equal(["$.paymentInstructions.paymentCard"], XRechnungRules.BrDe24A(RuleDocuments.Cii().Set("SpecifiedTradeSettlementPaymentMeans/TypeCode", "54").Input()));
    }

    public sealed class BrDe24B
    {
        [Fact]
        public void Holds_For_A_Card_Payment_Alone() =>
            Assert.Empty(XRechnungRules.BrDe24B(RuleDocuments.Ubl().Without("PayeeFinancialAccount").Set("PaymentMeansCode", "48").With("PaymentMeans", UblCard).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Card_Payment_With_An_Account() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe24B(RuleDocuments.Ubl().Set("PaymentMeansCode", "48").With("PaymentMeans", UblCard).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Card_Payment_With_An_Account() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe24B(RuleDocuments.Cii().Set("SpecifiedTradeSettlementPaymentMeans/TypeCode", "48").Input()));
    }

    public sealed class BrDe25A
    {
        [Fact]
        public void Holds_For_A_Ubl_Direct_Debit_With_A_Mandate() => Assert.Empty(XRechnungRules.BrDe25A(UblDirectDebit().Input()));

        [Fact]
        public void Holds_For_A_Cii_Direct_Debit_With_A_Mandate_In_The_Header() =>
            Assert.Empty(XRechnungRules.BrDe25A(RuleDocuments.Cii().Without("PayeePartyCreditorFinancialAccount").Set("SpecifiedTradeSettlementPaymentMeans/TypeCode", "59").With("ApplicableHeaderTradeSettlement", CiiMandate).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Direct_Debit_Without_A_Mandate() =>
            Assert.Equal(["$.paymentInstructions.directDebit"], XRechnungRules.BrDe25A(RuleDocuments.Ubl().Set("PaymentMeansCode", "59").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Direct_Debit_Without_Any_Of_Its_Terms() =>
            Assert.Equal(["$.paymentInstructions.directDebit"], XRechnungRules.BrDe25A(RuleDocuments.Cii().Set("SpecifiedTradeSettlementPaymentMeans/TypeCode", "59").Input()));
    }

    public sealed class BrDe25B
    {
        [Fact]
        public void Holds_For_A_Direct_Debit_Alone() => Assert.Empty(XRechnungRules.BrDe25B(CiiDirectDebit().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Direct_Debit_With_An_Account() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe25B(RuleDocuments.Ubl().Set("PaymentMeansCode", "59").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Direct_Debit_With_The_Payer_s_Institution() =>
            Assert.Equal(["$.paymentInstructions"], XRechnungRules.BrDe25B(CiiDirectDebit().With("SpecifiedTradeSettlementPaymentMeans", "<ram:PayerSpecifiedDebtorFinancialInstitution><ram:BICID>COBADEFFXXX</ram:BICID></ram:PayerSpecifiedDebtorFinancialInstitution>").Input()));
    }

    public sealed class BrDe30
    {
        private const string Path = "$.paymentInstructions.directDebit.bankAssignedCreditorIdentifier";

        [Fact]
        public void Holds_Without_A_Direct_Debit() => Assert.Empty(XRechnungRules.BrDe30(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Ubl_Seller_With_A_Sepa_Identifier() =>
            Assert.Empty(XRechnungRules.BrDe30(UblDirectDebit().With("AccountingSupplierParty/Party", "<cac:PartyIdentification><cbc:ID schemeID=\"SEPA\">DE98ZZZ09999999999</cbc:ID></cac:PartyIdentification>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Mandate_Without_A_Sepa_Identifier() => Assert.Equal([Path], XRechnungRules.BrDe30(UblDirectDebit().Input()));

        [Fact]
        public void Holds_For_A_Cii_Direct_Debit_With_A_Creditor_Identifier() =>
            Assert.Empty(XRechnungRules.BrDe30(CiiDirectDebit().With("ApplicableHeaderTradeSettlement", CiiCreditor).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Direct_Debit_Without_A_Creditor_Identifier() => Assert.Equal([Path], XRechnungRules.BrDe30(CiiDirectDebit().Input()));

        [Fact]
        public void Breaks_For_A_Cii_Creditor_Identifier_Alone() =>
            Assert.Equal([Path], XRechnungRules.BrDe30(RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement", CiiCreditor).Input()));
    }

    public sealed class BrDe31
    {
        private const string Path = "$.paymentInstructions.directDebit.debitedAccountIdentifier";

        [Fact]
        public void Holds_For_A_Mandate_With_A_Debited_Account() => Assert.Empty(XRechnungRules.BrDe31(UblDirectDebit().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Mandate_Without_A_Debited_Account() =>
            Assert.Equal([Path], XRechnungRules.BrDe31(UblDirectDebit().Without("PayerFinancialAccount").Input()));

        [Fact]
        public void Holds_For_A_Cii_Debited_Account_With_A_Mandate_Reference() =>
            Assert.Empty(XRechnungRules.BrDe31(CiiDirectDebit().With("ApplicableHeaderTradeSettlement", CiiMandate).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Debited_Account_Alone() => Assert.Equal([Path], XRechnungRules.BrDe31(CiiDirectDebit().Input()));

        [Fact]
        public void Breaks_For_A_Cii_Creditor_Identifier_Without_A_Debited_Account() =>
            Assert.Equal([Path], XRechnungRules.BrDe31(RuleDocuments.Cii().With("ApplicableHeaderTradeSettlement", CiiCreditor).Input()));
    }
}
