// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string LineRate = "$.lines[0].vatInformation.vatRate";
    private const string AllowanceRate = "$.documentLevelAllowances[0].vatRate";
    private const string ChargeRate = "$.documentLevelCharges[0].vatRate";

    public sealed class BrS05
    {
        [Fact]
        public void Holds_For_A_Positive_Rate() => Assert.Empty(VatCategoryRules.BrS05(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Rate_Of_Zero() => Assert.Equal([LineRate], VatCategoryRules.BrS05(RuleDocuments.Ubl().Set($"{UblLineCategory}/Percent", "0").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Line_Without_A_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrS05(RuleDocuments.Cii().Without($"{CiiLineTax}/RateApplicablePercent").Input()));
    }

    public sealed class BrS06
    {
        [Fact]
        public void Holds_For_A_Positive_Rate() => Assert.Empty(VatCategoryRules.BrS06(RuleDocuments.Ubl().With("Invoice", UblAllowance("S", "19")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Rate_Of_Zero() =>
            Assert.Equal([AllowanceRate], VatCategoryRules.BrS06(RuleDocuments.Cii().With(CiiHeaderSettlement, CiiAllowance("S", "0")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Allowance_Of_A_Line() =>
            Assert.Equal(["$.lines[0].allowances[0].vatRate"], VatCategoryRules.BrS06(RuleDocuments.Ubl().With("InvoiceLine", UblAllowance("S", "0")).Input()));
    }

    public sealed class BrS07
    {
        [Fact]
        public void Holds_For_A_Positive_Rate() => Assert.Empty(VatCategoryRules.BrS07(RuleDocuments.Cii().With(CiiHeaderSettlement, CiiAllowance("S", "19", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Rate_Of_Zero() =>
            Assert.Equal([ChargeRate], VatCategoryRules.BrS07(RuleDocuments.Ubl().With("Invoice", UblAllowance("S", "0", isCharge: true)).Input()));
    }

    public sealed class BrZ05
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrZ05(Ubl("Z").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrZ05(Cii("Z", "7").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Line_Without_A_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrZ05(Ubl("Z", rate: null).Input()));
    }

    public sealed class BrZ06
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrZ06(Cii("Z").With(CiiHeaderSettlement, CiiAllowance("Z")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([AllowanceRate], VatCategoryRules.BrZ06(Ubl("Z").With("Invoice", UblAllowance("Z", "7")).Input()));
    }

    public sealed class BrZ07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrZ07(Ubl("Z").With("Invoice", UblAllowance("Z", "0.00", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([ChargeRate], VatCategoryRules.BrZ07(Cii("Z").With(CiiHeaderSettlement, CiiAllowance("Z", "7", isCharge: true)).Input()));
    }

    public sealed class BrE05
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrE05(Cii("E").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrE05(Ubl("E", "7").Input()));
    }

    public sealed class BrE06
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrE06(Ubl("E").With("Invoice", UblAllowance("E")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Allowance_Without_A_Rate() =>
            Assert.Equal([AllowanceRate], VatCategoryRules.BrE06(Cii("E").With(CiiHeaderSettlement, CiiAllowance("E", rate: null)).Input()));
    }

    public sealed class BrE07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrE07(Cii("E").With(CiiHeaderSettlement, CiiAllowance("E", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([ChargeRate], VatCategoryRules.BrE07(Ubl("E").With("Invoice", UblAllowance("E", "7", isCharge: true)).Input()));
    }

    public sealed class BrAe05
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrAe05(Ubl("AE").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrAe05(Cii("AE", "19").Input()));
    }

    public sealed class BrAe06
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrAe06(Cii("AE").With(CiiHeaderSettlement, CiiAllowance("AE")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([AllowanceRate], VatCategoryRules.BrAe06(Ubl("AE").With("Invoice", UblAllowance("AE", "19")).Input()));
    }

    public sealed class BrAe07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrAe07(Ubl("AE").With("Invoice", UblAllowance("AE", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([ChargeRate], VatCategoryRules.BrAe07(Cii("AE").With(CiiHeaderSettlement, CiiAllowance("AE", "19", isCharge: true)).Input()));
    }

    public sealed class BrIc05
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrIc05(Cii("K").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrIc05(Ubl("K", "19").Input()));
    }

    public sealed class BrIc06
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrIc06(Ubl("K").With("Invoice", UblAllowance("K")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([AllowanceRate], VatCategoryRules.BrIc06(Cii("K").With(CiiHeaderSettlement, CiiAllowance("K", "19")).Input()));
    }

    public sealed class BrIc07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrIc07(Cii("K").With(CiiHeaderSettlement, CiiAllowance("K", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([ChargeRate], VatCategoryRules.BrIc07(Ubl("K").With("Invoice", UblAllowance("K", "19", isCharge: true)).Input()));
    }

    public sealed class BrIg05
    {
        [Fact]
        public void Holds_For_A_Ubl_Rate_Of_Zero_For_Igic() => Assert.Empty(VatCategoryRules.BrIg05(Ubl("L").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Negative_Rate_For_Igic() => Assert.Equal([LineRate], VatCategoryRules.BrIg05(Ubl("L", "-1").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Negative_Rate_For_Ipsi() => Assert.Equal([LineRate], VatCategoryRules.BrIg05(Cii("M", "-1").Input()));
    }

    public sealed class BrIg06
    {
        [Fact]
        public void Holds_For_A_Positive_Rate() => Assert.Empty(VatCategoryRules.BrIg06(Cii("M").With(CiiHeaderSettlement, CiiAllowance("M", "4")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Negative_Rate_For_Igic() =>
            Assert.Equal([AllowanceRate], VatCategoryRules.BrIg06(Ubl("L").With("Invoice", UblAllowance("L", "-1")).Input()));
    }

    public sealed class BrIg07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrIg07(Ubl("L").With("Invoice", UblAllowance("L", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Charge_Without_A_Rate_For_Ipsi() =>
            Assert.Equal([ChargeRate], VatCategoryRules.BrIg07(Cii("M").With(CiiHeaderSettlement, CiiAllowance("M", rate: null, isCharge: true)).Input()));
    }

    public sealed class BrIp05
    {
        [Fact]
        public void Holds_For_A_Ubl_Rate_Of_Zero_For_Ipsi() => Assert.Empty(VatCategoryRules.BrIp05(Ubl("M").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Rate_Of_Zero_For_Igic() => Assert.Equal([LineRate], VatCategoryRules.BrIp05(Cii("L").Input()));

        [Fact]
        public void Holds_For_A_Cii_Positive_Rate_For_Igic() => Assert.Empty(VatCategoryRules.BrIp05(Cii("L", "7").Input()));
    }

    public sealed class BrIp06
    {
        [Fact]
        public void Holds_For_A_Ubl_Rate_Of_Zero_For_Ipsi() => Assert.Empty(VatCategoryRules.BrIp06(Ubl("M").With("Invoice", UblAllowance("M")).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Rate_Of_Zero_For_Igic() =>
            Assert.Equal([AllowanceRate], VatCategoryRules.BrIp06(Cii("L").With(CiiHeaderSettlement, CiiAllowance("L")).Input()));
    }

    public sealed class BrIp07
    {
        [Fact]
        public void Holds_For_A_Cii_Positive_Rate_For_Igic() => Assert.Empty(VatCategoryRules.BrIp07(Cii("L").With(CiiHeaderSettlement, CiiAllowance("L", "7", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Negative_Rate_For_Ipsi() =>
            Assert.Equal([ChargeRate], VatCategoryRules.BrIp07(Ubl("M").With("Invoice", UblAllowance("M", "-1", isCharge: true)).Input()));
    }

    public sealed class BrG05
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrG05(Ubl("G").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([LineRate], VatCategoryRules.BrG05(Cii("G", "19").Input()));
    }

    public sealed class BrG06
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrG06(Cii("G").With(CiiHeaderSettlement, CiiAllowance("G")).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Positive_Rate() => Assert.Equal([AllowanceRate], VatCategoryRules.BrG06(Ubl("G").With("Invoice", UblAllowance("G", "19")).Input()));
    }

    public sealed class BrG07
    {
        [Fact]
        public void Holds_For_A_Rate_Of_Zero() => Assert.Empty(VatCategoryRules.BrG07(Ubl("G").With("Invoice", UblAllowance("G", isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Positive_Rate() => Assert.Equal([ChargeRate], VatCategoryRules.BrG07(Cii("G").With(CiiHeaderSettlement, CiiAllowance("G", "19", isCharge: true)).Input()));
    }

    public sealed class BrO05
    {
        [Fact]
        public void Holds_For_A_Line_Without_A_Rate() => Assert.Empty(VatCategoryRules.BrO05(Ubl("O", rate: null).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Rate_Of_Zero() => Assert.Equal([LineRate], VatCategoryRules.BrO05(Cii("O").Input()));
    }

    public sealed class BrO06
    {
        [Fact]
        public void Holds_For_An_Allowance_Without_A_Rate() => Assert.Empty(VatCategoryRules.BrO06(Cii("O", rate: null).With(CiiHeaderSettlement, CiiAllowance("O", rate: null)).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Rate_Of_Zero() => Assert.Equal([AllowanceRate], VatCategoryRules.BrO06(Ubl("O", rate: null).With("Invoice", UblAllowance("O")).Input()));
    }

    public sealed class BrO07
    {
        [Fact]
        public void Holds_For_A_Charge_Without_A_Rate() => Assert.Empty(VatCategoryRules.BrO07(Ubl("O", rate: null).With("Invoice", UblAllowance("O", rate: null, isCharge: true)).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Rate_Of_Zero() => Assert.Equal([ChargeRate], VatCategoryRules.BrO07(Cii("O", rate: null).With(CiiHeaderSettlement, CiiAllowance("O", isCharge: true)).Input()));
    }
}
