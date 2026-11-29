// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string TaxableAmount = "$.vatBreakdowns[0].taxableAmount";
    private const string TaxAmount = "$.vatBreakdowns[0].taxAmount";
    private const string UblTaxableAmount = "TaxSubtotal/TaxableAmount";
    private const string UblTaxAmount = "TaxSubtotal/TaxAmount";
    private const string UblLineAmount = "InvoiceLine/LineExtensionAmount";
    private const string CiiBasisAmount = "ApplicableHeaderTradeSettlement/ApplicableTradeTax/BasisAmount";
    private const string CiiCalculatedAmount = "ApplicableHeaderTradeSettlement/ApplicableTradeTax/CalculatedAmount";
    private const string CiiLineAmount = "SpecifiedTradeSettlementLineMonetarySummation/LineTotalAmount";

    public sealed class BrS08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() =>
            Assert.Empty(VatCategoryRules.BrS08(RuleDocuments.Ubl().Set(UblLineAmount, "100").Set(UblTaxableAmount, "100").Input()));

        [Fact]
        public void Holds_When_The_Ubl_Taxable_Amount_Is_Less_Than_One_Unit_Off() =>
            Assert.Empty(VatCategoryRules.BrS08(RuleDocuments.Ubl().Set(UblTaxableAmount, "0.99").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Far_Off() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrS08(RuleDocuments.Ubl().Set(UblTaxableAmount, "100").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Rate_Nothing_Uses() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrS08(RuleDocuments.Ubl().Set($"{UblBreakdownCategory}/Percent", "7").Input()));

        [Fact]
        public void Subtracts_A_Ubl_Allowance_Of_The_Category_And_Rate() =>
            Assert.Empty(VatCategoryRules.BrS08(RuleDocuments.Ubl().Set(UblLineAmount, "100").Set(UblTaxableAmount, "90").With("Invoice", UblAllowance("S", "19", amount: "10")).Input()));

        [Fact]
        public void Breaks_When_The_Cii_Taxable_Amount_Is_Not_Exact() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrS08(RuleDocuments.Cii().Set(CiiBasisAmount, "0.5").Input()));

        [Fact]
        public void Holds_When_The_Cii_Taxable_Amount_Is_The_Rounded_Sum_Of_The_Lines() =>
            Assert.Empty(VatCategoryRules.BrS08(RuleDocuments.Cii().Set(CiiLineAmount, "100.004").Set(CiiBasisAmount, "100").Input()));
    }

    public sealed class BrZ08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrZ08(Ubl("Z").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Not_Exact() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrZ08(Ubl("Z").Set(UblTaxableAmount, "0.5").Input()));

        [Fact]
        public void Holds_When_The_Cii_Taxable_Amount_Is_Less_Than_One_Unit_Off() =>
            Assert.Empty(VatCategoryRules.BrZ08(Cii("Z").Set(CiiBasisAmount, "0.5").Input()));

        [Fact]
        public void Breaks_When_The_Cii_Taxable_Amount_Is_Far_Off() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrZ08(Cii("Z").Set(CiiBasisAmount, "5").Input()));
    }

    public sealed class BrE08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrE08(Cii("E").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Not_The_Sum() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrE08(Ubl("E").Set(UblLineAmount, "100").Input()));
    }

    public sealed class BrAe08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrAe08(Ubl("AE").Input()));

        [Fact]
        public void Breaks_When_The_Cii_Taxable_Amount_Is_Not_The_Sum() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrAe08(Cii("AE").Set(CiiLineAmount, "100").Input()));
    }

    public sealed class BrIc08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrIc08(Cii("K").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Not_The_Sum() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrIc08(Ubl("K").Set(UblTaxableAmount, "100").Input()));
    }

    public sealed class BrIg08
    {
        [Fact]
        public void Holds_When_The_Ubl_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrIg08(Ubl("L", "7").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Far_Off() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrIg08(Ubl("L", "7").Set(UblTaxableAmount, "5").Input()));

        [Fact]
        public void Holds_For_Any_Cii_Taxable_Amount() => Assert.Empty(VatCategoryRules.BrIg08(Cii("M", "7").Set(CiiBasisAmount, "5").Input()));
    }

    public sealed class BrIp08
    {
        [Fact]
        public void Holds_When_The_Ubl_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrIp08(Ubl("M", "4").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Far_Off() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrIp08(Ubl("M", "4").Set(UblTaxableAmount, "5").Input()));

        [Fact]
        public void Holds_For_Any_Cii_Taxable_Amount() => Assert.Empty(VatCategoryRules.BrIp08(Cii("L", "7").Set(CiiBasisAmount, "5").Input()));
    }

    public sealed class BrG08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrG08(Ubl("G").Input()));

        [Fact]
        public void Breaks_When_The_Cii_Taxable_Amount_Is_Far_Off() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrG08(Cii("G").Set(CiiBasisAmount, "5").Input()));
    }

    public sealed class BrO08
    {
        [Fact]
        public void Holds_When_The_Taxable_Amount_Is_The_Sum_Of_The_Lines() => Assert.Empty(VatCategoryRules.BrO08(Cii("O", rate: null).Input()));

        [Fact]
        public void Breaks_When_The_Cii_Taxable_Amount_Is_Not_Exact() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrO08(Cii("O", rate: null).Set(CiiBasisAmount, "0.5").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Taxable_Amount_Is_Not_Exact() =>
            Assert.Equal([TaxableAmount], VatCategoryRules.BrO08(Ubl("O", rate: null).Set(UblTaxableAmount, "0.5").Input()));
    }

    public sealed class BrS09
    {
        [Fact]
        public void Holds_When_The_Tax_Amount_Is_The_Taxable_Amount_Times_The_Rate() =>
            Assert.Empty(VatCategoryRules.BrS09(RuleDocuments.Ubl().Set(UblTaxableAmount, "100").Set(UblTaxAmount, "19").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Tax_Amount_Is_One_Unit_Off() =>
            Assert.Equal([TaxAmount], VatCategoryRules.BrS09(RuleDocuments.Ubl().Set(UblTaxableAmount, "100").Set(UblTaxAmount, "20").Input()));

        [Fact]
        public void Breaks_When_The_Cii_Tax_Amount_Is_Far_Off() =>
            Assert.Equal([TaxAmount], VatCategoryRules.BrS09(RuleDocuments.Cii().Set(CiiBasisAmount, "100").Set(CiiCalculatedAmount, "25").Input()));
    }

    public sealed class BrZ09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrZ09(Ubl("Z").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrZ09(Cii("Z").Set(CiiCalculatedAmount, "1").Input()));
    }

    public sealed class BrE09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrE09(Cii("E").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrE09(Ubl("E").Set(UblTaxAmount, "1").Input()));
    }

    public sealed class BrAe09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrAe09(Ubl("AE").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrAe09(Cii("AE").Set(CiiCalculatedAmount, "1").Input()));
    }

    public sealed class BrIc09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrIc09(Cii("K").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrIc09(Ubl("K").Set(UblTaxAmount, "1").Input()));
    }

    public sealed class BrIg09
    {
        [Fact]
        public void Holds_When_The_Ubl_Tax_Amount_Is_The_Taxable_Amount_Times_The_Rate() =>
            Assert.Empty(VatCategoryRules.BrIg09(Ubl("L", "7").Set(UblTaxableAmount, "100").Set(UblTaxAmount, "7").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Tax_Amount_Is_Far_Off() =>
            Assert.Equal([TaxAmount], VatCategoryRules.BrIg09(Ubl("L", "7").Set(UblTaxableAmount, "100").Set(UblTaxAmount, "20").Input()));

        [Fact]
        public void Holds_For_Any_Cii_Tax_Amount() => Assert.Empty(VatCategoryRules.BrIg09(Cii("M", "4").Set(CiiCalculatedAmount, "20").Input()));
    }

    public sealed class BrIp09
    {
        [Fact]
        public void Holds_When_The_Ubl_Tax_Amount_Is_The_Taxable_Amount_Times_The_Rate() =>
            Assert.Empty(VatCategoryRules.BrIp09(Ubl("M", "4").Set(UblTaxableAmount, "100").Set(UblTaxAmount, "4").Input()));

        [Fact]
        public void Breaks_When_The_Ubl_Tax_Amount_Is_Far_Off() =>
            Assert.Equal([TaxAmount], VatCategoryRules.BrIp09(Ubl("M", "4").Set(UblTaxableAmount, "100").Set(UblTaxAmount, "20").Input()));

        [Fact]
        public void Holds_For_Any_Cii_Tax_Amount() => Assert.Empty(VatCategoryRules.BrIp09(Cii("L", "7").Set(CiiCalculatedAmount, "20").Input()));
    }

    public sealed class BrG09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrG09(Ubl("G").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrG09(Cii("G").Set(CiiCalculatedAmount, "1").Input()));
    }

    public sealed class BrO09
    {
        [Fact]
        public void Holds_For_A_Tax_Amount_Of_Zero() => Assert.Empty(VatCategoryRules.BrO09(Cii("O", rate: null).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrO09(Ubl("O", rate: null).Set(UblTaxAmount, "1").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Tax_Amount() => Assert.Equal([TaxAmount], VatCategoryRules.BrO09(Cii("O", rate: null).Set(CiiCalculatedAmount, "1").Input()));
    }
}
