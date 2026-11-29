// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules of EN 16931 (BR-S, BR-Z, BR-E, BR-AE, BR-IC,
/// BR-IG, BR-IP, BR-G, BR-O and BR-B) as the EN 16931 validation artefacts
/// test them, one method per rule, which returns the JSON path of every
/// place the invoice breaks it.
/// </summary>
/// <remarks>
/// <para>
/// The rules are checked in the document. The schematron of each syntax
/// tests them in its own way, and often differently from one category to
/// the next: it trims the category code or compares it exactly, asks for
/// the tax scheme VAT or not, compares an amount within one unit or exactly,
/// per VAT rate or not. The method follows each syntax's own test, so the
/// module reports what the KoSIT validator reports.
/// </para>
/// <para>
/// The CII schematron gives the rules of IGIC (L) the identifiers BR-IP and
/// those of IPSI (M) the identifiers BR-IG, the other way round from UBL and
/// the standard. The module reports the identifier the source of each syntax
/// gives, and the rule catalog words its message for each.
/// </para>
/// </remarks>
public static partial class VatCategoryRules
{
    // The VAT category codes (UNCL 5305) the rules are about.
    private const string StandardRated = "S";
    private const string ZeroRated = "Z";
    private const string Exempt = "E";
    private const string ReverseCharge = "AE";
    private const string IntraCommunity = "K";
    private const string Igic = "L";
    private const string Ipsi = "M";
    private const string Export = "G";
    private const string NotSubject = NotSubjectToVat;
    private const string SplitPayment = "B";

    /// <summary>Every VAT category rule, by its identifier.</summary>
    public static IReadOnlyDictionary<string, Func<RuleInput, IEnumerable<string>>> All { get; } =
        new Dictionary<string, Func<RuleInput, IEnumerable<string>>>(StringComparer.Ordinal)
        {
            ["BR-S-01"] = BrS01,
            ["BR-S-02"] = BrS02,
            ["BR-S-03"] = BrS03,
            ["BR-S-04"] = BrS04,
            ["BR-S-05"] = BrS05,
            ["BR-S-06"] = BrS06,
            ["BR-S-07"] = BrS07,
            ["BR-S-08"] = BrS08,
            ["BR-S-09"] = BrS09,
            ["BR-S-10"] = BrS10,
            ["BR-Z-01"] = BrZ01,
            ["BR-Z-02"] = BrZ02,
            ["BR-Z-03"] = BrZ03,
            ["BR-Z-04"] = BrZ04,
            ["BR-Z-05"] = BrZ05,
            ["BR-Z-06"] = BrZ06,
            ["BR-Z-07"] = BrZ07,
            ["BR-Z-08"] = BrZ08,
            ["BR-Z-09"] = BrZ09,
            ["BR-Z-10"] = BrZ10,
            ["BR-E-01"] = BrE01,
            ["BR-E-02"] = BrE02,
            ["BR-E-03"] = BrE03,
            ["BR-E-04"] = BrE04,
            ["BR-E-05"] = BrE05,
            ["BR-E-06"] = BrE06,
            ["BR-E-07"] = BrE07,
            ["BR-E-08"] = BrE08,
            ["BR-E-09"] = BrE09,
            ["BR-E-10"] = BrE10,
            ["BR-AE-01"] = BrAe01,
            ["BR-AE-02"] = BrAe02,
            ["BR-AE-03"] = BrAe03,
            ["BR-AE-04"] = BrAe04,
            ["BR-AE-05"] = BrAe05,
            ["BR-AE-06"] = BrAe06,
            ["BR-AE-07"] = BrAe07,
            ["BR-AE-08"] = BrAe08,
            ["BR-AE-09"] = BrAe09,
            ["BR-AE-10"] = BrAe10,
            ["BR-IC-01"] = BrIc01,
            ["BR-IC-02"] = BrIc02,
            ["BR-IC-03"] = BrIc03,
            ["BR-IC-04"] = BrIc04,
            ["BR-IC-05"] = BrIc05,
            ["BR-IC-06"] = BrIc06,
            ["BR-IC-07"] = BrIc07,
            ["BR-IC-08"] = BrIc08,
            ["BR-IC-09"] = BrIc09,
            ["BR-IC-10"] = BrIc10,
            ["BR-IC-11"] = BrIc11,
            ["BR-IC-12"] = BrIc12,
            ["BR-IG-01"] = BrIg01,
            ["BR-IG-02"] = BrIg02,
            ["BR-IG-03"] = BrIg03,
            ["BR-IG-04"] = BrIg04,
            ["BR-IG-05"] = BrIg05,
            ["BR-IG-06"] = BrIg06,
            ["BR-IG-07"] = BrIg07,
            ["BR-IG-08"] = BrIg08,
            ["BR-IG-09"] = BrIg09,
            ["BR-IG-10"] = BrIg10,
            ["BR-IP-01"] = BrIp01,
            ["BR-IP-02"] = BrIp02,
            ["BR-IP-03"] = BrIp03,
            ["BR-IP-04"] = BrIp04,
            ["BR-IP-05"] = BrIp05,
            ["BR-IP-06"] = BrIp06,
            ["BR-IP-07"] = BrIp07,
            ["BR-IP-08"] = BrIp08,
            ["BR-IP-09"] = BrIp09,
            ["BR-IP-10"] = BrIp10,
            ["BR-G-01"] = BrG01,
            ["BR-G-02"] = BrG02,
            ["BR-G-03"] = BrG03,
            ["BR-G-04"] = BrG04,
            ["BR-G-05"] = BrG05,
            ["BR-G-06"] = BrG06,
            ["BR-G-07"] = BrG07,
            ["BR-G-08"] = BrG08,
            ["BR-G-09"] = BrG09,
            ["BR-G-10"] = BrG10,
            ["BR-O-01"] = BrO01,
            ["BR-O-02"] = BrO02,
            ["BR-O-03"] = BrO03,
            ["BR-O-04"] = BrO04,
            ["BR-O-05"] = BrO05,
            ["BR-O-06"] = BrO06,
            ["BR-O-07"] = BrO07,
            ["BR-O-08"] = BrO08,
            ["BR-O-09"] = BrO09,
            ["BR-O-10"] = BrO10,
            ["BR-O-11"] = BrO11,
            ["BR-O-12"] = BrO12,
            ["BR-O-13"] = BrO13,
            ["BR-O-14"] = BrO14,
            ["BR-B-01"] = BrB01,
            ["BR-B-02"] = BrB02,
        };

    /// <summary>The category the rules BR-IG check in the syntax of the invoice: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    private static string IgRuleCategory(RuleInput input) => input.IsCii ? Ipsi : Igic;

    /// <summary>The category the rules BR-IP check in the syntax of the invoice: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    private static string IpRuleCategory(RuleInput input) => input.IsCii ? Igic : Ipsi;

    /// <summary>The path, when the rule is broken; nothing when it holds.</summary>
    private static string[] BrokenAt(bool broken, string path) => broken ? [path] : [];

    /// <summary>The tax categories of the VAT breakdowns, as <c>cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory</c> selects them from the root.</summary>
    private static IEnumerable<XElement> UblBreakdownCategories(RuleInput input) =>
        input.Root.Elements(Cac + "TaxTotal").Elements(Cac + "TaxSubtotal").Elements(Cac + "TaxCategory");

    /// <summary>The tax categories of every allowance and charge, as <c>//cac:AllowanceCharge/cac:TaxCategory</c> selects them.</summary>
    private static IEnumerable<XElement> UblAllowanceChargeCategories(RuleInput input) =>
        input.Root.Descendants(Cac + "AllowanceCharge").Elements(Cac + "TaxCategory");

    /// <summary>The tax categories of the allowances or, with <paramref name="isCharge"/>, charges: anywhere, or with <paramref name="documentLevelOnly"/> of the document level only.</summary>
    private static IEnumerable<XElement> UblAllowanceChargeCategories(RuleInput input, bool isCharge, bool documentLevelOnly) =>
        (documentLevelOnly ? input.Root.Elements(Cac + "AllowanceCharge") : input.Root.Descendants(Cac + "AllowanceCharge"))
            .Where(entry => entry.Elements(Cbc + "ChargeIndicator").Any(indicator => IsBoolean(indicator, isCharge)))
            .Elements(Cac + "TaxCategory");

    /// <summary>The tax categories of every invoiced item, as <c>//cac:ClassifiedTaxCategory</c> selects them.</summary>
    private static IEnumerable<XElement> UblItemCategories(RuleInput input) => input.Root.Descendants(Cac + "ClassifiedTaxCategory");

    /// <summary>
    /// The tax categories of the VAT breakdowns of <paramref name="code"/>
    /// under VAT, the code trimmed, each pointing at its breakdown: the
    /// context <c>/*/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory</c> of
    /// every category's rules on the breakdown.
    /// </summary>
    private static IEnumerable<RuleContext> UblBreakdownContexts(RuleInput input, string code) =>
        input.Root.Elements(Cac + "TaxTotal").Elements(Cac + "TaxSubtotal")
            .SelectMany((subtotal, index) => subtotal.Elements(Cac + "TaxCategory")
                .Where(new UblCategory(code).Matches)
                .Select(category => new RuleContext(category, RulePaths.Item("$.vatBreakdowns", index), InModel: true)));

    /// <summary>The tax categories of the invoiced items of <paramref name="code"/> under VAT, the code trimmed, each pointing at the VAT information of its line.</summary>
    private static IEnumerable<RuleContext> UblLineContexts(RuleInput input, string code) =>
        input.Lines.SelectMany((line, index) => line.Elements(Cac + "Item").Elements(Cac + "ClassifiedTaxCategory")
            .Where(new UblCategory(code).Matches)
            .Select(category => new RuleContext(category, RulePaths.Line(index) + ".vatInformation", InModel: true)));

    /// <summary>
    /// The tax categories of the allowances or, with <paramref name="isCharge"/>,
    /// charges of <paramref name="code"/> under VAT, anywhere in the document,
    /// each pointing at its entry: UBL's <c>cac:TaxCategory</c> with the code
    /// trimmed, CII's <c>ram:CategoryTradeTax</c> with the code exact.
    /// </summary>
    private static IEnumerable<RuleContext> AllowanceChargeContexts(RuleInput input, bool isCharge, string code) =>
        RuleContexts.AllowancesOrChargesAnywhere(input, isCharge).SelectMany(entry =>
            (input.IsCii
                ? entry.Element.Elements(Ram + "CategoryTradeTax").Where(tax => HasCiiCode(tax, code) && IsCiiVat(tax))
                : entry.Element.Elements(Cac + "TaxCategory").Where(new UblCategory(code).Matches))
            .Select(category => entry with { Element = category }));

    /// <summary>
    /// The category codes of the CII header trade taxes of <paramref name="code"/>,
    /// under VAT where <paramref name="underVat"/> asks for it, each pointing
    /// at its VAT breakdown: the context <c>ram:ApplicableTradeTax/ram:CategoryCode</c>.
    /// </summary>
    private static IEnumerable<RuleContext> CiiBreakdownCodeContexts(RuleInput input, string code, bool underVat = true) =>
        CiiBreakdownTaxes(input)
            .Where(entry => !underVat || IsCiiVat(entry.Tax))
            .SelectMany(entry => entry.Tax.Elements(Ram + "CategoryCode")
                .Where(category => category.Value == code)
                .Select(category => new RuleContext(category, entry.Path, InModel: true)));

    /// <summary>The CII header trade taxes of <paramref name="code"/> under VAT, each pointing at its VAT breakdown: the context <c>ram:ApplicableTradeTax</c>.</summary>
    private static IEnumerable<RuleContext> CiiBreakdownContexts(RuleInput input, string code) =>
        CiiBreakdownTaxes(input)
            .Where(entry => HasCiiCode(entry.Tax, code) && IsCiiVat(entry.Tax))
            .Select(entry => new RuleContext(entry.Tax, entry.Path, InModel: true));

    /// <summary>The CII trade taxes of the invoice lines of <paramref name="code"/> under VAT, each pointing at the VAT information of its line.</summary>
    private static IEnumerable<RuleContext> CiiLineContexts(RuleInput input, string code) =>
        input.Lines.SelectMany((line, index) => line.Elements(Ram + "SpecifiedLineTradeSettlement").Elements(Ram + "ApplicableTradeTax")
            .Where(tax => HasCiiCode(tax, code) && IsCiiVat(tax))
            .Select(tax => new RuleContext(tax, RulePaths.Line(index) + ".vatInformation", InModel: true)));

    /// <summary>The trade taxes of the CII header, each with the path of the VAT breakdown the model reads it into.</summary>
    private static IEnumerable<(XElement Tax, string Path)> CiiBreakdownTaxes(RuleInput input) =>
        (RuleContexts.HeaderSettlement(input)?.Elements(Ram + "ApplicableTradeTax") ?? [])
            .Select((tax, index) => (tax, RulePaths.Item("$.vatBreakdowns", index)));

    /// <summary>Whether a CII trade tax carries <paramref name="code"/>, as <c>ram:CategoryCode = 'X'</c> compares it: exactly.</summary>
    private static bool HasCiiCode(XElement tax, string code) => tax.Elements(Ram + "CategoryCode").Any(category => category.Value == code);

    /// <summary>A UBL tax category of a VAT category code, as a predicate of the schematron selects it.</summary>
    /// <param name="Code">The VAT category code.</param>
    /// <param name="Trimmed">Whether the code is compared after <c>normalize-space</c> rather than exactly.</param>
    /// <param name="UnderVat">Whether the category counts only under the tax scheme VAT.</param>
    private readonly record struct UblCategory(string Code, bool Trimmed = true, bool UnderVat = true)
    {
        /// <summary>Whether <paramref name="category"/> is one the predicate selects.</summary>
        /// <param name="category">A <c>cac:TaxCategory</c> or <c>cac:ClassifiedTaxCategory</c>.</param>
        public bool Matches(XElement category)
        {
            var (code, trimmed) = (Code, Trimmed);

            return category.Elements(Cbc + "ID").Any(id => (trimmed ? NormalizeSpace(id.Value) : id.Value) == code)
                && (!UnderVat || IsUblVat(category));
        }
    }
}
