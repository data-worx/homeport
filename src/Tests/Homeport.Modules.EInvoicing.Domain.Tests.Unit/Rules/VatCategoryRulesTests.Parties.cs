// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string Seller = "$.seller.vatIdentifier";
    private const string Buyer = "$.buyer.vatIdentifier";

    public sealed class BrS02
    {
        [Fact]
        public void Holds_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrS02(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrS02(RuleDocuments.Ubl().Without(UblSellerTaxScheme).Input()));

        [Fact]
        public void Holds_With_The_Vat_Identifier_Of_A_Tax_Representative() =>
            Assert.Empty(VatCategoryRules.BrS02(RuleDocuments.Ubl().Without(UblSellerTaxScheme).With("Invoice", UblTaxRepresentative).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Under_Another_Tax_Scheme() =>
            Assert.Equal([Seller], VatCategoryRules.BrS02(RuleDocuments.Ubl().Set($"{UblLineCategory}/TaxScheme/ID", "GST").Input()));

        [Fact]
        public void Breaks_For_Every_Cii_Line_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrS02(RuleDocuments.Cii().Without(CiiSellerRegistration).Input()));

        [Fact]
        public void Holds_For_A_Cii_Seller_Tax_Registration_Identifier() =>
            Assert.Empty(VatCategoryRules.BrS02(RuleDocuments.Cii().SetAttribute($"{CiiSellerRegistration}/ID", "schemeID", "FC").Input()));
    }

    public sealed class BrS03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrS03(RuleDocuments.Ubl().With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrS03(RuleDocuments.Ubl().Without(UblSellerTaxScheme).With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrS03(RuleDocuments.Cii().Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("S", "19")).Input()));
    }

    public sealed class BrS04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrS04(RuleDocuments.Cii().With(CiiHeaderSettlement, CiiAllowance("S", "19", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Charge_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrS04(RuleDocuments.Ubl().Without(UblSellerTaxScheme).With("Invoice", UblAllowance("S", "19", isCharge: true)).Input()));

        [Fact]
        public void Holds_For_A_Ubl_Allowance_Without_A_Seller_Identifier() =>
            Assert.Empty(VatCategoryRules.BrS04(RuleDocuments.Ubl().Without(UblSellerTaxScheme).Set($"{UblLineCategory}/ID", "Z").With("Invoice", UblAllowance("S", "19")).Input()));
    }

    public sealed class BrZ02
    {
        [Fact]
        public void Holds_For_A_Line_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrZ02(Ubl("Z").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrZ02(Cii("Z").Without(CiiSellerRegistration).Input()));
    }

    public sealed class BrZ03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrZ03(Ubl("Z").With("Invoice", UblAllowance("Z")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrZ03(Ubl("Z").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("Z")).Input()));
    }

    public sealed class BrZ04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrZ04(Cii("Z").With(CiiHeaderSettlement, CiiAllowance("Z", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrZ04(Cii("Z").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("Z", isCharge: true)).Input()));
    }

    public sealed class BrE02
    {
        [Fact]
        public void Holds_For_A_Line_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrE02(Cii("E").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrE02(Ubl("E").Without(UblSellerTaxScheme).Input()));
    }

    public sealed class BrE03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrE03(Cii("E").With(CiiHeaderSettlement, CiiAllowance("E")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrE03(Cii("E").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("E")).Input()));
    }

    public sealed class BrE04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrE04(Ubl("E").With("Invoice", UblAllowance("E", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Charge_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrE04(Ubl("E").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("E", isCharge: true)).Input()));
    }

    public sealed class BrAe02
    {
        [Fact]
        public void Holds_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrAe02(Ubl("AE").With("AccountingCustomerParty/Party", UblBuyerVatIdentifier).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Buyer_Identifier() => Assert.Equal([Buyer], VatCategoryRules.BrAe02(Ubl("AE").Input()));

        [Fact]
        public void Holds_With_The_Ubl_Buyer_Legal_Registration_Identifier() =>
            Assert.Empty(VatCategoryRules.BrAe02(Ubl("AE").With("AccountingCustomerParty/Party/PartyLegalEntity", "<cbc:CompanyID>123456</cbc:CompanyID>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrAe02(Ubl("AE").Without(UblSellerTaxScheme).With("AccountingCustomerParty/Party", UblBuyerVatIdentifier).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Without_A_Buyer_Identifier() => Assert.Equal([Buyer], VatCategoryRules.BrAe02(Cii("AE").Input()));

        [Fact]
        public void Holds_With_The_Cii_Buyer_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrAe02(Cii("AE").With("BuyerTradeParty", CiiBuyerVatIdentifier).Input()));
    }

    public sealed class BrAe03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrAe03(Cii("AE").With("BuyerTradeParty", CiiBuyerVatIdentifier).With(CiiHeaderSettlement, CiiAllowance("AE")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Without_A_Buyer_Identifier() =>
            Assert.Equal([Buyer], VatCategoryRules.BrAe03(Ubl("AE").With("Invoice", UblAllowance("AE")).Input()));
    }

    public sealed class BrAe04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrAe04(Ubl("AE").With("AccountingCustomerParty/Party", UblBuyerVatIdentifier).With("Invoice", UblAllowance("AE", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Without_A_Buyer_Identifier() =>
            Assert.Equal([Buyer], VatCategoryRules.BrAe04(Cii("AE").With(CiiHeaderSettlement, CiiAllowance("AE", isCharge: true)).Input()));
    }

    public sealed class BrIc02
    {
        [Fact]
        public void Holds_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrIc02(Cii("K").With("BuyerTradeParty", CiiBuyerVatIdentifier).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Buyer_Vat_Identifier() => Assert.Equal([Buyer], VatCategoryRules.BrIc02(Ubl("K").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Identifier_Under_Another_Tax_Scheme() =>
            Assert.Equal([Seller], VatCategoryRules.BrIc02(Ubl("K").Set($"{UblSellerTaxScheme}/TaxScheme/ID", "GST").With("AccountingCustomerParty/Party", UblBuyerVatIdentifier).Input()));
    }

    public sealed class BrIc03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrIc03(Ubl("K").With("AccountingCustomerParty/Party", UblBuyerVatIdentifier).With("Invoice", UblAllowance("K")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Buyer_Vat_Identifier() =>
            Assert.Equal([Buyer], VatCategoryRules.BrIc03(Cii("K").With(CiiHeaderSettlement, CiiAllowance("K")).Input()));
    }

    public sealed class BrIc04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_And_Buyer_Vat_Identifiers() =>
            Assert.Empty(VatCategoryRules.BrIc04(Cii("K").With("BuyerTradeParty", CiiBuyerVatIdentifier).With(CiiHeaderSettlement, CiiAllowance("K", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Charge_Without_A_Buyer_Vat_Identifier() =>
            Assert.Equal([Buyer], VatCategoryRules.BrIc04(Ubl("K").With("Invoice", UblAllowance("K", isCharge: true)).Input()));
    }

    public sealed class BrIg02
    {
        [Fact]
        public void Holds_For_A_Ubl_Line_Of_Igic_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrIg02(Ubl("L").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Of_Igic_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIg02(Ubl("L").Without(UblSellerTaxScheme).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Of_Ipsi_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIg02(Cii("M").Without(CiiSellerRegistration).Input()));
    }

    public sealed class BrIg03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrIg03(Ubl("L").With("Invoice", UblAllowance("L")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Of_Ipsi_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIg03(Cii("M").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("M")).Input()));
    }

    public sealed class BrIg04
    {
        [Fact]
        public void Breaks_For_A_Ubl_Charge_Of_Igic_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIg04(Ubl("L").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("L", isCharge: true)).Input()));

        [Fact]
        public void Holds_For_A_Ubl_Charge_Whose_Code_Is_Not_Exact() =>
            Assert.Empty(VatCategoryRules.BrIg04(Ubl("L").Without(UblSellerTaxScheme).With("Invoice", UblAllowance(" L ", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Of_Ipsi_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIg04(Cii("M").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("M", isCharge: true)).Input()));
    }

    public sealed class BrIp02
    {
        [Fact]
        public void Holds_For_A_Ubl_Line_Of_Ipsi_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrIp02(Ubl("M").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Of_Igic_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIp02(Cii("L").Without(CiiSellerRegistration).Input()));
    }

    public sealed class BrIp03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrIp03(Cii("L").With(CiiHeaderSettlement, CiiAllowance("L")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Of_Ipsi_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIp03(Ubl("M").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("M")).Input()));
    }

    public sealed class BrIp04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrIp04(Ubl("M").With("Invoice", UblAllowance("M", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Of_Igic_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrIp04(Cii("L").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("L", isCharge: true)).Input()));
    }

    public sealed class BrG02
    {
        [Fact]
        public void Holds_For_A_Line_With_The_Seller_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrG02(Ubl("G").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Identifier_Under_Another_Tax_Scheme() =>
            Assert.Equal([Seller], VatCategoryRules.BrG02(Ubl("G").Set($"{UblSellerTaxScheme}/TaxScheme/ID", "GST").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Seller_Tax_Registration_Identifier_Alone() =>
            Assert.Equal([Seller], VatCategoryRules.BrG02(Cii("G").SetAttribute($"{CiiSellerRegistration}/ID", "schemeID", "FC").Input()));
    }

    public sealed class BrG03
    {
        [Fact]
        public void Holds_For_An_Allowance_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrG03(Ubl("G").With("Invoice", UblAllowance("G")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrG03(Cii("G").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("G")).Input()));
    }

    public sealed class BrG04
    {
        [Fact]
        public void Holds_For_A_Charge_With_The_Seller_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrG04(Cii("G").With(CiiHeaderSettlement, CiiAllowance("G", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Charge_Without_A_Seller_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrG04(Ubl("G").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("G", isCharge: true)).Input()));
    }

    public sealed class BrO02
    {
        [Fact]
        public void Holds_Without_Any_Vat_Identifier() => Assert.Empty(VatCategoryRules.BrO02(Ubl("O").Without(UblSellerTaxScheme).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Vat_Identifier() => Assert.Equal([Seller], VatCategoryRules.BrO02(Ubl("O").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Buyer_Vat_Identifier() =>
            Assert.Equal([Buyer], VatCategoryRules.BrO02(Cii("O").Without(CiiSellerRegistration).With("BuyerTradeParty", CiiBuyerVatIdentifier).Input()));
    }

    public sealed class BrO03
    {
        [Fact]
        public void Holds_For_An_Allowance_Without_Any_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrO03(Cii("O").Without(CiiSellerRegistration).With(CiiHeaderSettlement, CiiAllowance("O", rate: null)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_With_A_Seller_Vat_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrO03(Ubl("O").With("Invoice", UblAllowance("O", rate: null)).Input()));
    }

    public sealed class BrO04
    {
        [Fact]
        public void Holds_For_A_Charge_Without_Any_Vat_Identifier() =>
            Assert.Empty(VatCategoryRules.BrO04(Ubl("O").Without(UblSellerTaxScheme).With("Invoice", UblAllowance("O", rate: null, isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_With_A_Seller_Vat_Identifier() =>
            Assert.Equal([Seller], VatCategoryRules.BrO04(Cii("O").With(CiiHeaderSettlement, CiiAllowance("O", rate: null, isCharge: true)).Input()));
    }
}
