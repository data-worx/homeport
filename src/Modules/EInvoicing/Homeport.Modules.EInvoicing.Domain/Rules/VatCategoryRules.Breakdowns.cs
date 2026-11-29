// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules on the invoice as a whole: that a category used
/// on a line, an allowance or a charge has its VAT breakdown (BR-x-01), the
/// rules of split payment (BR-B), of intra-community supply on delivery
/// (BR-IC-11, BR-IC-12) and of services not subject to VAT beside other
/// categories (BR-O-11 to BR-O-14).
/// </summary>
public static partial class VatCategoryRules
{
    private const string BreakdownsPath = "$.vatBreakdowns";

    // The country code of Italy (ISO 3166-1), where split payment applies.
    private const string Italy = "IT";

    /// <summary>BR-S-01: an invoice that uses the category standard rated (S) carries a VAT breakdown of it.</summary>
    /// <remarks>UBL counts the category under any tax scheme; CII asks for one more breakdown or line, and one more breakdown or allowance or charge, than none.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS01(RuleInput input) =>
        UsedCategoryHasBreakdowns(input, StandardRated, new UblCategory(StandardRated, UnderVat: false), new UblCategory(StandardRated, UnderVat: false));

    /// <summary>BR-Z-01: an invoice that uses the category zero rated (Z) carries exactly one VAT breakdown of it.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ01(RuleInput input) => UsedCategoryHasOneBreakdown(input, ZeroRated);

    /// <summary>BR-E-01: an invoice that uses the category exempt from VAT (E) carries exactly one VAT breakdown of it.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE01(RuleInput input) => UsedCategoryHasOneBreakdown(input, Exempt);

    /// <summary>BR-AE-01: an invoice that uses the category reverse charge (AE) carries exactly one VAT breakdown of it.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe01(RuleInput input) => UsedCategoryHasOneBreakdown(input, ReverseCharge);

    /// <summary>BR-IC-01: an invoice that uses the category intra-community supply (K) carries exactly one VAT breakdown of it.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc01(RuleInput input) => UsedCategoryHasOneBreakdown(input, IntraCommunity);

    /// <summary>BR-G-01: an invoice that uses the category export outside the EU (G) carries exactly one VAT breakdown of it.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG01(RuleInput input) => UsedCategoryHasOneBreakdown(input, Export);

    /// <summary>BR-O-01: an invoice that uses the category not subject to VAT (O) carries exactly one VAT breakdown of it.</summary>
    /// <remarks>CII accepts no breakdown of the category at all, even where a line or an allowance uses it.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return UsedCategoryHasOneBreakdown(input, NotSubject);
        }

        var counts = CiiCategoryCounts(input, NotSubject);

        return BrokenAt(!(counts.Breakdowns == 0 || (counts.Breakdowns == 1 && (counts.Lines > 0 || counts.AllowancesAndCharges > 0))), BreakdownsPath);
    }

    /// <summary>BR-IG-01: an invoice that uses the category of the rule carries a VAT breakdown of it: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <remarks>UBL asks for a breakdown with the code exact and under any tax scheme where the category is used, and for none with the code trimmed under VAT where it is not.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg01(RuleInput input) =>
        UsedCategoryHasBreakdowns(input, IgRuleCategory(input), new UblCategory(Igic, Trimmed: false, UnderVat: false), new UblCategory(Igic));

    /// <summary>BR-IP-01: an invoice that uses the category of the rule carries a VAT breakdown of it: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <remarks>UBL asks for a breakdown with the code exact under VAT where the category is used, and for none with the code trimmed where it is not.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp01(RuleInput input) =>
        UsedCategoryHasBreakdowns(input, IpRuleCategory(input), new UblCategory(Ipsi, Trimmed: false), new UblCategory(Ipsi));

    /// <summary>BR-B-01: an invoice with the category split payment (B) is a domestic Italian invoice: every country code is <c>IT</c>.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrB01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var countries = input.IsCii ? input.Root.Descendants(Ram + "CountryID") : input.Root.Descendants(Cbc + "IdentificationCode");

        return BrokenAt(UsesSplitPayment(input) && countries.Any(country => country.Value != Italy), RulePaths.Invoice);
    }

    /// <summary>BR-B-02: an invoice with the category split payment (B) uses no category standard rated (S).</summary>
    /// <remarks>UBL looks at the VAT breakdowns, the document level allowances and charges and every invoiced item, CII at every category code.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrB02(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            var codes = input.Root.Descendants(Ram + "CategoryCode").ToList();

            return BrokenAt(codes.Any(code => code.Value == SplitPayment) && codes.Any(code => code.Value == StandardRated), RulePaths.Invoice);
        }

        var categories = UblBreakdownCategories(input)
            .Concat(input.Root.Elements(Cac + "AllowanceCharge").Elements(Cac + "TaxCategory"))
            .Concat(UblItemCategories(input))
            .ToList();

        return BrokenAt(categories.Any(new UblCategory(SplitPayment, Trimmed: false, UnderVat: false).Matches) && categories.Any(new UblCategory(StandardRated, Trimmed: false, UnderVat: false).Matches), RulePaths.Invoice);
    }

    /// <summary>BR-IC-11: an invoice with a VAT breakdown of intra-community supply (K) carries an actual delivery date (BT-72) or an invoicing period (BG-14).</summary>
    /// <remarks>UBL checks the invoice once and asks for a date of more than one character or any part of the period; CII checks every such breakdown and asks for the delivery date or the start or end of the period.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc11(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const string path = "$.deliveryInformation.actualDeliveryDate";
        if (input.IsCii)
        {
            var delivered = CiiHeaderDelivery(input).Elements(Ram + "ActualDeliverySupplyChainEvent").Elements(Ram + "OccurrenceDateTime").Elements(Udt + "DateTimeString").Any();

            return CiiBreakdownCodeContexts(input, IntraCommunity)
                .Where(context => !(delivered || context.Element.Parent!.Parent!.Elements(Ram + "BillingSpecifiedPeriod").Elements().Any(IsPeriodBoundary)))
                .Select(_ => path);
        }

        var hasDate = StringLength(input.Root.Elements(Cac + "Delivery").Elements(Cbc + "ActualDeliveryDate").FirstOrDefault()?.Value ?? string.Empty) > 1;

        return BrokenAt(HasUblBreakdownOf(input, IntraCommunity) && !(hasDate || input.Root.Elements(Cac + "InvoicePeriod").Elements().Any()), path);
    }

    /// <summary>BR-IC-12: an invoice with a VAT breakdown of intra-community supply (K) carries the deliver to country code (BT-80).</summary>
    /// <remarks>UBL checks the invoice once and asks for a code of more than one character; CII checks every such breakdown and asks for the element.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc12(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const string path = "$.deliveryInformation.deliverToAddress.countryCode";
        if (input.IsCii)
        {
            var hasCountry = CiiHeaderDelivery(input).Elements(Ram + "ShipToTradeParty").Elements(Ram + "PostalTradeAddress").Elements(Ram + "CountryID").Any();

            return hasCountry ? [] : CiiBreakdownCodeContexts(input, IntraCommunity).Select(_ => path);
        }

        var country = input.Root.Elements(Cac + "Delivery").Elements(Cac + "DeliveryLocation").Elements(Cac + "Address")
            .Elements(Cac + "Country").Elements(Cbc + "IdentificationCode").FirstOrDefault();

        return BrokenAt(HasUblBreakdownOf(input, IntraCommunity) && StringLength(country?.Value ?? string.Empty) <= 1, path);
    }

    /// <summary>BR-O-11: an invoice with a VAT breakdown not subject to VAT (O) carries no VAT breakdown of another category.</summary>
    /// <remarks>UBL counts a category without a code as another; CII looks at every trade tax with a code, a line's included, under any tax type.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO11(RuleInput input) =>
        NotSubjectAlone(input, UblBreakdownCategories, CiiAnyOtherTradeTax, BreakdownsPath);

    /// <summary>BR-O-12: an invoice with a VAT breakdown not subject to VAT (O) carries no invoice line of another category.</summary>
    /// <remarks>CII tests exactly what it tests for BR-O-11.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO12(RuleInput input) =>
        NotSubjectAlone(input, UblItemCategories, CiiAnyOtherTradeTax, "$.lines");

    /// <summary>BR-O-13: an invoice with a VAT breakdown not subject to VAT (O) carries no document level allowance of another category.</summary>
    /// <remarks>UBL looks at allowances anywhere in the document; CII at every allowance and charge, under any tax type.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO13(RuleInput input) =>
        NotSubjectAlone(input, ublInput => UblAllowanceChargeCategories(ublInput, isCharge: false, documentLevelOnly: false), CiiAnyOtherCategoryTradeTax, "$.documentLevelAllowances");

    /// <summary>BR-O-14: an invoice with a VAT breakdown not subject to VAT (O) carries no document level charge of another category.</summary>
    /// <remarks>CII tests exactly what it tests for BR-O-13.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO14(RuleInput input) =>
        NotSubjectAlone(input, ublInput => UblAllowanceChargeCategories(ublInput, isCharge: true, documentLevelOnly: false), CiiAnyOtherCategoryTradeTax, "$.documentLevelCharges");

    /// <summary>
    /// BR-S-01, BR-IG-01 and BR-IP-01: in UBL, where the category is used
    /// by an allowance, a charge or an item it is in a breakdown <paramref name="present"/>
    /// selects, and where it is not, no breakdown <paramref name="absent"/>
    /// selects is; in CII, a line and an allowance or charge each count with
    /// the breakdowns to at least two.
    /// </summary>
    private static IEnumerable<string> UsedCategoryHasBreakdowns(RuleInput input, string code, UblCategory present, UblCategory absent)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            var counts = CiiCategoryCounts(input, code);

            return BrokenAt(
                !((counts.Lines + counts.Breakdowns >= 2 || counts.Lines == 0)
                    && (counts.AllowancesAndCharges + counts.Breakdowns >= 2 || counts.AllowancesAndCharges == 0)),
                BreakdownsPath);
        }

        // The use is counted as the rule's own category: S under any tax scheme, L and M under VAT.
        var used = code == StandardRated ? new UblCategory(code, UnderVat: false) : new UblCategory(code);
        var isUsed = UblAllowanceChargeCategories(input).Concat(UblItemCategories(input)).Any(used.Matches);
        var holds = isUsed
            ? UblBreakdownCategories(input).Any(present.Matches)
            : !UblBreakdownCategories(input).Any(absent.Matches);

        return BrokenAt(!holds, BreakdownsPath);
    }

    /// <summary>
    /// The rules BR-x-01 of Z, E, AE, K, G and, in UBL, O: where any tax
    /// category under VAT, a breakdown's included, or any item uses the
    /// category, exactly one breakdown does; in CII, either nothing uses it,
    /// or exactly one breakdown and a line or an allowance or charge does.
    /// </summary>
    private static IEnumerable<string> UsedCategoryHasOneBreakdown(RuleInput input, string code)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            var counts = CiiCategoryCounts(input, code);
            var holds = (counts.Breakdowns == 0 && counts.Lines == 0 && counts.AllowancesAndCharges == 0)
                || (counts.Breakdowns == 1 && (counts.Lines > 0 || counts.AllowancesAndCharges > 0));

            return BrokenAt(!holds, BreakdownsPath);
        }

        var category = new UblCategory(code);
        var isUsed = input.Root.Descendants(Cac + "TaxCategory").Concat(UblItemCategories(input)).Any(category.Matches);

        return BrokenAt(isUsed && UblBreakdownCategories(input).Count(category.Matches) != 1, BreakdownsPath);
    }

    /// <summary>
    /// The rules BR-O-11 to BR-O-14: an invoice with a breakdown not subject
    /// to VAT carries no category of another code among what <paramref name="ublOthers"/>
    /// selects; in CII, for every such breakdown, nothing <paramref name="ciiOther"/> finds.
    /// </summary>
    private static IEnumerable<string> NotSubjectAlone(RuleInput input, Func<RuleInput, IEnumerable<XElement>> ublOthers, Func<RuleInput, bool> ciiOther, string path)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsCii)
        {
            return ciiOther(input) ? CiiBreakdownContexts(input, NotSubject).Select(_ => path) : [];
        }

        // normalize-space(cbc:ID) != 'O' holds for a category without a code, too.
        var other = ublOthers(input).Any(category => IsUblVat(category) && NormalizeSpace(category.Element(Cbc + "ID")?.Value) != NotSubject);

        return BrokenAt(HasUblBreakdownOf(input, NotSubject) && other, path);
    }

    /// <summary>Whether the UBL invoice carries a VAT breakdown of <paramref name="code"/> under VAT, the code trimmed.</summary>
    private static bool HasUblBreakdownOf(RuleInput input, string code) => UblBreakdownCategories(input).Any(new UblCategory(code).Matches);

    /// <summary>Whether the UBL or CII invoice names split payment anywhere, as <c>cbc:ID = 'B'</c> or <c>ram:CategoryCode = 'B'</c> compares: exactly.</summary>
    private static bool UsesSplitPayment(RuleInput input)
    {
        if (input.IsCii)
        {
            return input.Root.Descendants(Ram + "CategoryCode").Any(code => code.Value == SplitPayment);
        }

        var splitPayment = new UblCategory(SplitPayment, Trimmed: false, UnderVat: false);

        return input.Root.Descendants(Cac + "TaxCategory").Concat(UblItemCategories(input)).Any(splitPayment.Matches);
    }

    /// <summary>Whether any CII trade tax, a line's included, carries a code other than not subject to VAT.</summary>
    private static bool CiiAnyOtherTradeTax(RuleInput input) =>
        input.Root.Descendants(Ram + "ApplicableTradeTax").Elements(Ram + "CategoryCode").Any(code => code.Value != NotSubject);

    /// <summary>Whether any CII allowance or charge, a line's included, carries a code other than not subject to VAT.</summary>
    private static bool CiiAnyOtherCategoryTradeTax(RuleInput input) =>
        input.Root.Descendants(Ram + "CategoryTradeTax").Elements(Ram + "CategoryCode").Any(code => code.Value != NotSubject);

    /// <summary>How often a CII invoice uses <paramref name="code"/>, exactly and under any tax type: in line trade taxes, in header trade taxes and in allowances and charges.</summary>
    private static (int Lines, int Breakdowns, int AllowancesAndCharges) CiiCategoryCounts(RuleInput input, string code) =>
        (input.Root.Descendants(Ram + "SpecifiedLineTradeSettlement").Elements(Ram + "ApplicableTradeTax").Count(tax => HasCiiCode(tax, code)),
            input.Root.Descendants(Ram + "ApplicableHeaderTradeSettlement").Elements(Ram + "ApplicableTradeTax").Count(tax => HasCiiCode(tax, code)),
            input.Root.Descendants(Ram + "CategoryTradeTax").Count(tax => HasCiiCode(tax, code)));

    /// <summary>The delivery of the CII header, as <c>/rsm:CrossIndustryInvoice/rsm:SupplyChainTradeTransaction/ram:ApplicableHeaderTradeDelivery</c> selects it.</summary>
    private static IEnumerable<XElement> CiiHeaderDelivery(RuleInput input) =>
        input.Root.Elements(Rsm + "SupplyChainTradeTransaction").Elements(Ram + "ApplicableHeaderTradeDelivery");

    /// <summary>Whether an element of a CII billing period is its start or its end.</summary>
    private static bool IsPeriodBoundary(XElement element) => element.Name == Ram + "StartDateTime" || element.Name == Ram + "EndDateTime";
}
