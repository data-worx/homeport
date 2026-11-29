// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string ExemptionReason = "$.vatBreakdowns[0].exemptionReason";

    public sealed class BrS10
    {
        [Fact]
        public void Holds_Without_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrS10(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Exemption_Reason() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrS10(RuleDocuments.Ubl().With(UblBreakdownCategory, UblExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Exemption_Reason_Code() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrS10(RuleDocuments.Cii().With(CiiHeaderTax, "<ram:ExemptionReasonCode>VATEX-EU-79-C</ram:ExemptionReasonCode>").Input()));
    }

    public sealed class BrZ10
    {
        [Fact]
        public void Holds_Without_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrZ10(Cii("Z").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Exemption_Reason() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrZ10(Ubl("Z").With(UblBreakdownCategory, UblExemptionReason).Input()));
    }

    public sealed class BrE10
    {
        [Fact]
        public void Holds_With_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrE10(Ubl("E").With(UblBreakdownCategory, UblExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_Without_An_Exemption_Reason() => Assert.Equal([ExemptionReason], VatCategoryRules.BrE10(Cii("E").Input()));
    }

    public sealed class BrAe10
    {
        [Fact]
        public void Holds_With_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrAe10(Cii("AE").With(CiiHeaderTax, CiiExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Without_An_Exemption_Reason() => Assert.Equal([ExemptionReason], VatCategoryRules.BrAe10(Ubl("AE").Input()));
    }

    public sealed class BrIc10
    {
        [Fact]
        public void Holds_With_An_Exemption_Reason_Code() =>
            Assert.Empty(VatCategoryRules.BrIc10(Ubl("K").With(UblBreakdownCategory, "<cbc:TaxExemptionReasonCode>VATEX-EU-IC</cbc:TaxExemptionReasonCode>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_Without_An_Exemption_Reason() => Assert.Equal([ExemptionReason], VatCategoryRules.BrIc10(Cii("K").Input()));
    }

    public sealed class BrIg10
    {
        [Fact]
        public void Holds_Without_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrIg10(Ubl("L").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Exemption_Reason_Of_Igic() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrIg10(Ubl("L").With(UblBreakdownCategory, UblExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Exemption_Reason_Of_Ipsi() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrIg10(Cii("M").With(CiiHeaderTax, CiiExemptionReason).Input()));
    }

    public sealed class BrIp10
    {
        [Fact]
        public void Holds_Without_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrIp10(Cii("L").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Exemption_Reason_Of_Igic() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrIp10(Cii("L").With(CiiHeaderTax, CiiExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Exemption_Reason_Of_Ipsi() =>
            Assert.Equal([ExemptionReason], VatCategoryRules.BrIp10(Ubl("M").With(UblBreakdownCategory, UblExemptionReason).Input()));
    }

    public sealed class BrG10
    {
        [Fact]
        public void Holds_With_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrG10(Cii("G").With(CiiHeaderTax, CiiExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Breakdown_Without_An_Exemption_Reason() => Assert.Equal([ExemptionReason], VatCategoryRules.BrG10(Ubl("G").Input()));
    }

    public sealed class BrO10
    {
        [Fact]
        public void Holds_With_An_Exemption_Reason() => Assert.Empty(VatCategoryRules.BrO10(Ubl("O", rate: null).With(UblBreakdownCategory, UblExemptionReason).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Breakdown_Without_An_Exemption_Reason() => Assert.Equal([ExemptionReason], VatCategoryRules.BrO10(Cii("O", rate: null).Input()));
    }
}
