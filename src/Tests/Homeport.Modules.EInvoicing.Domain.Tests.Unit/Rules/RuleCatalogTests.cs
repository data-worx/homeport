// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Documents;
using Homeport.Modules.EInvoicing.Domain.Findings;
using Homeport.Modules.EInvoicing.Domain.Rules;
using Homeport.Modules.EInvoicing.Domain.RuleSets;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed class RuleCatalogTests
{
    public sealed class LoadEmbedded
    {
        // The rule IDs `BR-` and two digits of the EN 16931 validation
        // artefacts, tag validation-1.3.17, in both preprocessed schematrons.
        private static readonly string[] CoreRuleIds =
        [
            "BR-01", "BR-02", "BR-03", "BR-04", "BR-05", "BR-06", "BR-07", "BR-08", "BR-09", "BR-10",
            "BR-11", "BR-12", "BR-13", "BR-14", "BR-15", "BR-16", "BR-17", "BR-18", "BR-19", "BR-20",
            "BR-21", "BR-22", "BR-23", "BR-24", "BR-25", "BR-26", "BR-27", "BR-28", "BR-29", "BR-30",
            "BR-31", "BR-32", "BR-33", "BR-36", "BR-37", "BR-38", "BR-41", "BR-42", "BR-43", "BR-44",
            "BR-45", "BR-46", "BR-47", "BR-48", "BR-49", "BR-50", "BR-51", "BR-52", "BR-53", "BR-54",
            "BR-55", "BR-56", "BR-57", "BR-61", "BR-62", "BR-63", "BR-64", "BR-65",
        ];

        // The rule IDs `BR-CO-` of the same artefacts.
        private static readonly string[] CalculationRuleIds =
        [
            "BR-CO-03", "BR-CO-04", "BR-CO-05", "BR-CO-06", "BR-CO-07", "BR-CO-08", "BR-CO-09", "BR-CO-10",
            "BR-CO-11", "BR-CO-12", "BR-CO-13", "BR-CO-14", "BR-CO-15", "BR-CO-16", "BR-CO-17", "BR-CO-18",
            "BR-CO-19", "BR-CO-20", "BR-CO-21", "BR-CO-22", "BR-CO-23", "BR-CO-24", "BR-CO-26",
        ];

        // The rule IDs `BR-DEC-` of the same artefacts.
        private static readonly string[] DecimalRuleIds =
        [
            "BR-DEC-01", "BR-DEC-02", "BR-DEC-05", "BR-DEC-06", "BR-DEC-09", "BR-DEC-10", "BR-DEC-11",
            "BR-DEC-12", "BR-DEC-13", "BR-DEC-14", "BR-DEC-15", "BR-DEC-16", "BR-DEC-17", "BR-DEC-18",
            "BR-DEC-19", "BR-DEC-20", "BR-DEC-23", "BR-DEC-24", "BR-DEC-25", "BR-DEC-27", "BR-DEC-28",
        ];

        // The rule IDs `BR-CL-` of the same artefacts.
        private static readonly string[] CodeListRuleIds =
        [
            "BR-CL-01", "BR-CL-03", "BR-CL-04", "BR-CL-05", "BR-CL-06", "BR-CL-07", "BR-CL-08", "BR-CL-10",
            "BR-CL-11", "BR-CL-13", "BR-CL-14", "BR-CL-15", "BR-CL-16", "BR-CL-17", "BR-CL-18", "BR-CL-19",
            "BR-CL-20", "BR-CL-21", "BR-CL-22", "BR-CL-23", "BR-CL-24", "BR-CL-25", "BR-CL-26",
        ];

        // The rule IDs of the VAT categories, `BR-S-` to `BR-B-`, of the same artefacts.
        private static readonly string[] VatCategoryRuleIds =
        [
            "BR-S-01", "BR-S-02", "BR-S-03", "BR-S-04", "BR-S-05", "BR-S-06", "BR-S-07", "BR-S-08", "BR-S-09", "BR-S-10",
            "BR-Z-01", "BR-Z-02", "BR-Z-03", "BR-Z-04", "BR-Z-05", "BR-Z-06", "BR-Z-07", "BR-Z-08", "BR-Z-09", "BR-Z-10",
            "BR-E-01", "BR-E-02", "BR-E-03", "BR-E-04", "BR-E-05", "BR-E-06", "BR-E-07", "BR-E-08", "BR-E-09", "BR-E-10",
            "BR-AE-01", "BR-AE-02", "BR-AE-03", "BR-AE-04", "BR-AE-05", "BR-AE-06", "BR-AE-07", "BR-AE-08", "BR-AE-09", "BR-AE-10",
            "BR-IC-01", "BR-IC-02", "BR-IC-03", "BR-IC-04", "BR-IC-05", "BR-IC-06", "BR-IC-07", "BR-IC-08", "BR-IC-09", "BR-IC-10",
            "BR-IC-11", "BR-IC-12", "BR-IG-01", "BR-IG-02", "BR-IG-03", "BR-IG-04", "BR-IG-05", "BR-IG-06", "BR-IG-07", "BR-IG-08",
            "BR-IG-09", "BR-IG-10", "BR-IP-01", "BR-IP-02", "BR-IP-03", "BR-IP-04", "BR-IP-05", "BR-IP-06", "BR-IP-07", "BR-IP-08",
            "BR-IP-09", "BR-IP-10", "BR-G-01", "BR-G-02", "BR-G-03", "BR-G-04", "BR-G-05", "BR-G-06", "BR-G-07", "BR-G-08",
            "BR-G-09", "BR-G-10", "BR-O-01", "BR-O-02", "BR-O-03", "BR-O-04", "BR-O-05", "BR-O-06", "BR-O-07", "BR-O-08",
            "BR-O-09", "BR-O-10", "BR-O-11", "BR-O-12", "BR-O-13", "BR-O-14", "BR-B-01", "BR-B-02",
        ];

        // The rule IDs `BR-DE-`, `BR-DE-TMP-` and `BR-TMP-` but BR-TMP-CVD-01 of the
        // XRechnung schematron, tag v2.6.0, in its schematron of UBL or of CII.
        private static readonly string[] XRechnungRuleIds =
        [
            "BR-DE-1", "BR-DE-2", "BR-DE-3", "BR-DE-4", "BR-DE-5", "BR-DE-6", "BR-DE-7", "BR-DE-8", "BR-DE-9", "BR-DE-10",
            "BR-DE-11", "BR-DE-14", "BR-DE-15", "BR-DE-16", "BR-DE-17", "BR-DE-18", "BR-DE-19", "BR-DE-20", "BR-DE-21", "BR-DE-22",
            "BR-DE-23-a", "BR-DE-23-b", "BR-DE-24-a", "BR-DE-24-b", "BR-DE-25-a", "BR-DE-25-b", "BR-DE-26", "BR-DE-27", "BR-DE-28", "BR-DE-30",
            "BR-DE-31", "BR-DE-TMP-32", "BR-TMP-2", "BR-TMP-3", "BR-TMP-4", "BR-TMP-5", "BR-TMP-6", "BR-TMP-7",
        ];

        // The rule IDs `BR-DEX-` of the same schematron.
        private static readonly string[] XRechnungExtensionRuleIds =
        [
            "BR-DEX-01", "BR-DEX-02", "BR-DEX-03", "BR-DEX-04", "BR-DEX-05", "BR-DEX-06", "BR-DEX-07", "BR-DEX-08",
            "BR-DEX-09", "BR-DEX-10", "BR-DEX-11", "BR-DEX-12", "BR-DEX-13", "BR-DEX-14", "BR-DEX-15",
        ];

        // The rule IDs `BR-DE-CVD-` and BR-TMP-CVD-01 of the same schematron.
        private static readonly string[] XRechnungCvdRuleIds =
        [
            "BR-DE-CVD-01", "BR-DE-CVD-02", "BR-DE-CVD-03", "BR-DE-CVD-04", "BR-DE-CVD-05", "BR-DE-CVD-06-a", "BR-DE-CVD-06-b", "BR-TMP-CVD-01",
        ];

        private static readonly RuleCatalog Catalog = RuleCatalog.LoadEmbedded();

        private static IEnumerable<RuleDefinition> En16931Rules => Catalog.Rules.Where(rule => rule.Standard == "EN 16931 validation artefacts");

        [Fact]
        public void Lists_The_Core_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CoreRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 core rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Calculation_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CalculationRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 calculation rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Decimal_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(DecimalRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 decimal rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Code_List_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(CodeListRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 code-list rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Vat_Category_Rules_Of_The_Validation_Artefacts() =>
            Assert.Equal(VatCategoryRuleIds, Catalog.Rules.Where(rule => rule.Group == "EN 16931 VAT category rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Extension_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungExtensionRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung Extension rules").Select(rule => rule.Id));

        [Fact]
        public void Lists_The_Cvd_Rules_Of_The_XRechnung_Schematron() =>
            Assert.Equal(XRechnungCvdRuleIds, Catalog.Rules.Where(rule => rule.Group == "XRechnung CVD rules").Select(rule => rule.Id));

        [Fact]
        public void Checks_The_XRechnung_Rules_Under_Every_Rule_Set_Of_XRechnung() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnung, RuleSet.XRechnungExtension, RuleSet.XRechnungCvd }, rule.RuleSets));

        [Fact]
        public void Checks_The_Extension_Rules_Only_Under_XRechnung_Extension() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung Extension rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnungExtension }, rule.RuleSets));

        [Fact]
        public void Checks_The_Cvd_Rules_Only_Under_XRechnung_CVD() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "XRechnung CVD rules"),
                rule => Assert.Equal(new HashSet<RuleSet> { RuleSet.XRechnungCvd }, rule.RuleSets));

        [Fact]
        public void Takes_The_XRechnung_Rules_From_The_XRechnung_Schematron() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group.StartsWith("XRechnung ", StringComparison.Ordinal)),
                rule => Assert.Equal("XRechnung Schematron", rule.Standard));

        [Fact]
        public void Words_The_Cii_Message_Only_Of_The_Rules_Of_Igic_And_Ipsi() =>
            Assert.Equal(
                VatCategoryRuleIds.Where(id => id.StartsWith("BR-IG-", StringComparison.Ordinal) || id.StartsWith("BR-IP-", StringComparison.Ordinal)),
                Catalog.Rules.Where(rule => rule.MessageInCii is not null).Select(rule => rule.Id));

        [Fact]
        public void Lists_Only_Rules_The_Module_Implements() =>
            Assert.Empty(Catalog.Rules.Select(rule => rule.Id).Except(InvoiceRules.Implementations.Keys));

        [Fact]
        public void Implements_Only_Rules_It_Lists() =>
            Assert.Empty(InvoiceRules.Implementations.Keys.Except(Catalog.Rules.Select(rule => rule.Id)));

        [Fact]
        public void Checks_The_Rules_Of_EN_16931_Under_Every_Rule_Set() =>
            Assert.All(En16931Rules, rule => Assert.Equal(Enum.GetValues<RuleSet>().ToHashSet(), rule.RuleSets));

        [Fact]
        public void Takes_Every_Rule_From_A_Standard_The_Module_Declares() =>
            Assert.All(Catalog.Rules, rule => Assert.Contains(rule.Standard, new[] { "EN 16931 validation artefacts", "XRechnung Schematron" }));

        [Fact]
        public void Weighs_BR_51_As_A_Warning_In_Ubl_And_Fatal_In_Cii()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "BR-51");

            Assert.Equal(
                (FindingSeverity.Warning, FindingSeverity.Warning, FindingSeverity.Fatal),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931), rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.En16931), rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.En16931)));
        }

        [Fact]
        public void Weighs_BR_CO_16_As_Information_Only_In_A_Ubl_Invoice_Of_XRechnung_Extension()
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == "BR-CO-16");

            Assert.Equal(
                (FindingSeverity.Information, FindingSeverity.Fatal, FindingSeverity.Fatal, FindingSeverity.Fatal),
                (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblCreditNote, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.XRechnungExtension),
                    rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung)));
        }

        [Theory]
        [InlineData("BR-CL-21", FindingSeverity.Warning)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_Configuration_Does(string id, FindingSeverity severity) =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(severity, Catalog.Rules.Single(rule => rule.Id == id).SeverityIn(syntax, RuleSet.XRechnung)));

        [Theory]
        [InlineData("BR-CL-10", FindingSeverity.Information)]
        [InlineData("BR-CL-11", FindingSeverity.Information)]
        [InlineData("BR-CL-21", FindingSeverity.Information)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        [InlineData("BR-CL-24", FindingSeverity.Information)]
        [InlineData("BR-CL-25", FindingSeverity.Information)]
        [InlineData("BR-CL-26", FindingSeverity.Information)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_Extension_Configuration_Does(string id, FindingSeverity severity)
        {
            var rule = Catalog.Rules.Single(rule => rule.Id == id);

            Assert.Equal((severity, severity), (rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnungExtension), rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.XRechnungExtension)));
        }

        [Theory]
        [InlineData("BR-CL-13", FindingSeverity.Information)]
        [InlineData("BR-CL-21", FindingSeverity.Warning)]
        [InlineData("BR-CL-23", FindingSeverity.Warning)]
        public void Weighs_A_Code_List_Rule_As_The_XRechnung_CVD_Configuration_Does(string id, FindingSeverity severity) =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(severity, Catalog.Rules.Single(rule => rule.Id == id).SeverityIn(syntax, RuleSet.XRechnungCvd)));

        [Fact]
        public void Weighs_BR_CL_13_As_Fatal_Under_XRechnung() =>
            Assert.All(
                Enum.GetValues<InvoiceSyntax>(),
                syntax => Assert.Equal(FindingSeverity.Fatal, Catalog.Rules.Single(rule => rule.Id == "BR-CL-13").SeverityIn(syntax, RuleSet.XRechnung)));

        [Fact]
        public void Weighs_The_Code_List_Rules_As_Fatal_Under_EN_16931() =>
            Assert.All(
                Catalog.Rules.Where(rule => rule.Group == "EN 16931 code-list rules"),
                rule => Assert.Equal(FindingSeverity.Fatal, rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931)));

        [Fact]
        public void Gives_A_Reason_For_Every_Override() =>
            Assert.All(Catalog.Rules.SelectMany(rule => rule.Overrides), entry => Assert.False(string.IsNullOrWhiteSpace(entry.Reason)));

        [Fact]
        public void Names_A_Business_Term_For_Every_Semantic_Rule_Of_EN_16931() =>
            Assert.All(En16931Rules.Where(rule => rule.Group != "EN 16931 UBL syntax rules"), rule => Assert.Matches("^B[TG]-[0-9]+$", rule.BusinessTerm));

        [Fact]
        public void Names_Only_Business_Terms_Of_EN_16931() =>
            Assert.All(Catalog.Rules.Where(rule => rule.BusinessTerm is not null), rule => Assert.Matches("^B[TG]-[0-9]+$", rule.BusinessTerm));
    }

    public sealed class Constructor
    {
        [Fact]
        public void Refuses_A_Rule_Listed_Twice()
        {
            var rule = new RuleDefinition("BR-01", "Group", "Standard", "BT-24", FindingSeverity.Fatal, null, null, "Message", new HashSet<RuleSet>());

            Assert.Throws<ArgumentException>(() => new RuleCatalog([rule, rule]));
        }
    }

    public sealed class MessageIn
    {
        private static readonly RuleDefinition Rule = new("BR-99", "Group", "Standard", null, FindingSeverity.Fatal, null, null, "Message", new HashSet<RuleSet>())
        {
            MessageInCii = "Message in CII",
        };

        [Fact]
        public void Gives_The_Message_Of_Cii_In_Cii() => Assert.Equal("Message in CII", Rule.MessageIn(InvoiceSyntax.Cii));

        [Fact]
        public void Gives_The_Rule_s_Own_Message_In_Ubl() => Assert.Equal("Message", Rule.MessageIn(InvoiceSyntax.UblCreditNote));

        [Fact]
        public void Falls_Back_To_The_Rule_s_Own_Message_Without_One_Of_Cii() =>
            Assert.Equal("Message", (Rule with { MessageInCii = null }).MessageIn(InvoiceSyntax.Cii));
    }

    public sealed class SeverityIn
    {
        private static readonly RuleDefinition Rule = new("BR-99", "Group", "Standard", null, FindingSeverity.Fatal, FindingSeverity.Warning, null, "Message", new HashSet<RuleSet> { RuleSet.XRechnung })
        {
            Overrides = [new SeverityOverride(RuleSet.XRechnung, Syntax: null, FindingSeverity.Information, "Reason")],
        };

        [Fact]
        public void Prefers_An_Override_Of_The_Rule_Set_To_The_Severity_Of_The_Syntax() =>
            Assert.Equal(FindingSeverity.Information, Rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.XRechnung));

        [Fact]
        public void Falls_Back_To_The_Severity_Of_The_Syntax_Under_Another_Rule_Set() =>
            Assert.Equal(FindingSeverity.Warning, Rule.SeverityIn(InvoiceSyntax.UblInvoice, RuleSet.En16931));

        [Fact]
        public void Falls_Back_To_The_Rule_s_Own_Severity() =>
            Assert.Equal(FindingSeverity.Fatal, Rule.SeverityIn(InvoiceSyntax.Cii, RuleSet.En16931));
    }
}
