// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string Breakdowns = "$.vatBreakdowns";

    public sealed class BrS01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Standard_Rated() => Assert.Empty(VatCategoryRules.BrS01(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrS01(RuleDocuments.Ubl().Set($"{UblBreakdownCategory}/ID", "Z").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Nothing_Uses() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrS01(RuleDocuments.Ubl().Set($"{UblLineCategory}/ID", "Z").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrS01(RuleDocuments.Cii().Set($"{CiiHeaderTax}/CategoryCode", "Z").Input()));

        [Fact]
        public void Holds_For_A_Cii_Breakdown_Nothing_Uses() =>
            Assert.Empty(VatCategoryRules.BrS01(RuleDocuments.Cii().Set($"{CiiLineTax}/CategoryCode", "Z").Input()));
    }

    public sealed class BrZ01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Zero_Rated() => Assert.Empty(VatCategoryRules.BrZ01(Ubl("Z").Input()));

        [Fact]
        public void Breaks_For_Two_Ubl_Breakdowns_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrZ01(Ubl("Z").With("TaxTotal", UblSubtotal("Z")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrZ01(Cii("Z").Set($"{CiiHeaderTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrE01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Exempt() => Assert.Empty(VatCategoryRules.BrE01(Cii("E").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrE01(Ubl("E").Set($"{UblBreakdownCategory}/ID", "S").Input()));
    }

    public sealed class BrAe01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Under_Reverse_Charge() => Assert.Empty(VatCategoryRules.BrAe01(Ubl("AE").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrAe01(RuleDocuments.Cii().With(CiiHeaderSettlement, CiiAllowance("AE")).Input()));
    }

    public sealed class BrIc01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Of_Intra_Community_Supply() => Assert.Empty(VatCategoryRules.BrIc01(Cii("K").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIc01(Ubl("K").Set($"{UblBreakdownCategory}/ID", "S").Input()));
    }

    public sealed class BrG01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Of_Export() => Assert.Empty(VatCategoryRules.BrG01(Ubl("G").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_Nothing_Uses() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrG01(Cii("G").Set($"{CiiLineTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrO01
    {
        [Fact]
        public void Holds_For_A_Line_And_A_Breakdown_Not_Subject_To_Vat() => Assert.Empty(VatCategoryRules.BrO01(Ubl("O").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrO01(Ubl("O").Set($"{UblBreakdownCategory}/ID", "S").Input()));

        [Fact]
        public void Holds_For_A_Cii_Line_Without_A_Breakdown_Of_The_Category() =>
            Assert.Empty(VatCategoryRules.BrO01(Cii("O").Set($"{CiiHeaderTax}/CategoryCode", "S").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_Nothing_Uses() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrO01(Cii("O").Set($"{CiiLineTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrIg01
    {
        [Fact]
        public void Holds_For_A_Ubl_Line_And_A_Breakdown_Of_Igic() => Assert.Empty(VatCategoryRules.BrIg01(Ubl("L").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Of_Igic_Without_A_Breakdown() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIg01(Ubl("L").Set($"{UblBreakdownCategory}/ID", "S").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Whose_Code_Is_Not_Exact() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIg01(Ubl("L").Set($"{UblBreakdownCategory}/ID", " L ").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Of_Ipsi_Without_A_Breakdown() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIg01(Cii("M").Set($"{CiiHeaderTax}/CategoryCode", "S").Input()));

        [Fact]
        public void Holds_For_A_Cii_Line_Of_Igic_Without_A_Breakdown() =>
            Assert.Empty(VatCategoryRules.BrIg01(Cii("L").Set($"{CiiHeaderTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrIp01
    {
        [Fact]
        public void Holds_For_A_Ubl_Line_And_A_Breakdown_Of_Ipsi() => Assert.Empty(VatCategoryRules.BrIp01(Ubl("M").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Of_Ipsi_Without_A_Breakdown() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIp01(Ubl("M").Set($"{UblBreakdownCategory}/ID", "S").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Of_Igic_Without_A_Breakdown() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrIp01(Cii("L").Set($"{CiiHeaderTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrB01
    {
        [Fact]
        public void Holds_Without_Split_Payment() => Assert.Empty(VatCategoryRules.BrB01(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_Split_Payment_Outside_Italy() => Assert.Equal(["$"], VatCategoryRules.BrB01(Ubl("B").Input()));

        [Fact]
        public void Holds_For_A_Ubl_Invoice_With_Split_Payment_Within_Italy() =>
            Assert.Empty(VatCategoryRules.BrB01(Ubl("B")
                .Set("AccountingSupplierParty/Party/PostalAddress/Country/IdentificationCode", "IT")
                .Set("AccountingCustomerParty/Party/PostalAddress/Country/IdentificationCode", "IT")
                .Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_With_Split_Payment_And_A_Buyer_Outside_Italy() =>
            Assert.Equal(["$"], VatCategoryRules.BrB01(Cii("B").Set("SellerTradeParty/PostalTradeAddress/CountryID", "IT").Input()));

        [Fact]
        public void Holds_For_A_Cii_Invoice_With_Split_Payment_Within_Italy() =>
            Assert.Empty(VatCategoryRules.BrB01(Cii("B")
                .Set("SellerTradeParty/PostalTradeAddress/CountryID", "IT")
                .Set("BuyerTradeParty/PostalTradeAddress/CountryID", "IT")
                .Input()));
    }

    public sealed class BrB02
    {
        [Fact]
        public void Holds_For_Split_Payment_Alone() => Assert.Empty(VatCategoryRules.BrB02(Ubl("B").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Standard_Rated_Beside_Split_Payment() =>
            Assert.Equal(["$"], VatCategoryRules.BrB02(Ubl("B").With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Standard_Rated_Beside_Split_Payment() =>
            Assert.Equal(["$"], VatCategoryRules.BrB02(Cii("B").With(CiiHeaderSettlement, CiiAllowance("S", "19")).Input()));
    }

    public sealed class BrIc11
    {
        private const string Path = "$.deliveryInformation.actualDeliveryDate";

        [Fact]
        public void Holds_Without_A_Breakdown_Of_Intra_Community_Supply() => Assert.Empty(VatCategoryRules.BrIc11(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Delivery_Date_Or_Period() => Assert.Equal([Path], VatCategoryRules.BrIc11(Ubl("K").Without("Delivery").Input()));

        [Fact]
        public void Holds_For_A_Ubl_Actual_Delivery_Date() =>
            Assert.Empty(VatCategoryRules.BrIc11(Ubl("K").Without("Delivery").With("Invoice", "<cac:Delivery><cbc:ActualDeliveryDate>2026-11-20</cbc:ActualDeliveryDate></cac:Delivery>").Input()));

        [Fact]
        public void Holds_For_A_Ubl_Invoicing_Period() =>
            Assert.Empty(VatCategoryRules.BrIc11(Ubl("K").Without("Delivery").With("Invoice", "<cac:InvoicePeriod><cbc:StartDate>2026-11-01</cbc:StartDate></cac:InvoicePeriod>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Delivery_Date_Or_Period() => Assert.Equal([Path], VatCategoryRules.BrIc11(Cii("K").Without("ActualDeliverySupplyChainEvent").Input()));

        [Fact]
        public void Holds_For_A_Cii_Actual_Delivery_Date() =>
            Assert.Empty(VatCategoryRules.BrIc11(Cii("K").Without("ActualDeliverySupplyChainEvent").With(
                "ApplicableHeaderTradeDelivery",
                "<ram:ActualDeliverySupplyChainEvent><ram:OccurrenceDateTime><udt:DateTimeString format=\"102\">20261120</udt:DateTimeString></ram:OccurrenceDateTime></ram:ActualDeliverySupplyChainEvent>").Input()));

        [Fact]
        public void Holds_For_A_Cii_Start_Of_The_Invoicing_Period() =>
            Assert.Empty(VatCategoryRules.BrIc11(Cii("K").Without("ActualDeliverySupplyChainEvent").With(
                CiiHeaderSettlement,
                "<ram:BillingSpecifiedPeriod><ram:StartDateTime><udt:DateTimeString format=\"102\">20261101</udt:DateTimeString></ram:StartDateTime></ram:BillingSpecifiedPeriod>").Input()));
    }

    public sealed class BrIc12
    {
        private const string Path = "$.deliveryInformation.deliverToAddress.countryCode";
        private const string UblDeliverTo = "<cac:Delivery><cac:DeliveryLocation><cac:Address><cac:Country><cbc:IdentificationCode>{0}</cbc:IdentificationCode></cac:Country></cac:Address></cac:DeliveryLocation></cac:Delivery>";

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Deliver_To_Country() => Assert.Equal([Path], VatCategoryRules.BrIc12(Ubl("K").Input()));

        [Fact]
        public void Holds_For_A_Ubl_Deliver_To_Country() =>
            Assert.Empty(VatCategoryRules.BrIc12(Ubl("K").With("Invoice", UblDeliverTo.Replace("{0}", "FR", StringComparison.Ordinal)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Deliver_To_Country_Of_One_Character() =>
            Assert.Equal([Path], VatCategoryRules.BrIc12(Ubl("K").With("Invoice", UblDeliverTo.Replace("{0}", "F", StringComparison.Ordinal)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Deliver_To_Country() => Assert.Equal([Path], VatCategoryRules.BrIc12(Cii("K").Input()));

        [Fact]
        public void Holds_For_A_Cii_Deliver_To_Country() =>
            Assert.Empty(VatCategoryRules.BrIc12(Cii("K").With(
                "ApplicableHeaderTradeDelivery",
                "<ram:ShipToTradeParty><ram:PostalTradeAddress><ram:CountryID>FR</ram:CountryID></ram:PostalTradeAddress></ram:ShipToTradeParty>").Input()));
    }

    public sealed class BrO11
    {
        [Fact]
        public void Holds_For_A_Breakdown_Not_Subject_To_Vat_Alone() => Assert.Empty(VatCategoryRules.BrO11(Ubl("O").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Of_Another_Category() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrO11(Ubl("O").With("TaxTotal", UblSubtotal("S")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Trade_Tax_Of_Another_Category_On_A_Line() =>
            Assert.Equal([Breakdowns], VatCategoryRules.BrO11(Cii("O").Set($"{CiiLineTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrO12
    {
        [Fact]
        public void Holds_For_Lines_Not_Subject_To_Vat() => Assert.Empty(VatCategoryRules.BrO12(Cii("O").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Of_Another_Category() =>
            Assert.Equal(["$.lines"], VatCategoryRules.BrO12(Ubl("O").Set($"{UblLineCategory}/ID", "S").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Of_Another_Category() =>
            Assert.Equal(["$.lines"], VatCategoryRules.BrO12(Cii("O").Set($"{CiiLineTax}/CategoryCode", "S").Input()));
    }

    public sealed class BrO13
    {
        [Fact]
        public void Holds_For_An_Allowance_Not_Subject_To_Vat() =>
            Assert.Empty(VatCategoryRules.BrO13(Ubl("O").With("Invoice", UblAllowance("O", rate: null)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Of_Another_Category() =>
            Assert.Equal(["$.documentLevelAllowances"], VatCategoryRules.BrO13(Ubl("O").With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Of_Another_Category() =>
            Assert.Equal(["$.documentLevelAllowances"], VatCategoryRules.BrO13(Cii("O").With(CiiHeaderSettlement, CiiAllowance("S", "19")).Input()));
    }

    public sealed class BrO14
    {
        [Fact]
        public void Holds_For_An_Allowance_Of_Another_Category() =>
            Assert.Empty(VatCategoryRules.BrO14(Ubl("O").With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Charge_Of_Another_Category() =>
            Assert.Equal(["$.documentLevelCharges"], VatCategoryRules.BrO14(Ubl("O").With("Invoice", UblAllowance("S", "19", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Of_Another_Category() =>
            Assert.Equal(["$.documentLevelCharges"], VatCategoryRules.BrO14(Cii("O").With(CiiHeaderSettlement, CiiAllowance("S", "19", isCharge: true)).Input()));
    }
}
