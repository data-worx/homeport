// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;
using static Homeport.Modules.EInvoicing.Domain.Rules.XPathNumbers;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules on the amounts of a VAT breakdown: its taxable
/// amount is the sum of what the lines, allowances and charges of the
/// category come to (BR-x-08), and its tax amount follows from the rate
/// (BR-x-09).
/// </summary>
/// <remarks>
/// UBL sums the line net amounts and the document level allowances and
/// charges unrounded; CII rounds each of the three sums to two decimals.
/// Where a rule compares within one unit, the schematron computes the
/// bounds from untyped text, so as xs:double: UBL casts the bound back to
/// xs:decimal, CII compares the upper bound as a double.
/// </remarks>
public static partial class VatCategoryRules
{
    // The tolerance the rules allow, either way, where they compare within one unit.
    private const decimal Tolerance = 1m;

    private const string UblInvoiceLine = "InvoiceLine";
    private const string UblCreditNoteLine = "CreditNoteLine";

    /// <summary>BR-S-08: for every VAT rate of a breakdown standard rated (S), the taxable amount is, within one unit, the sum of the lines, allowances and charges of the category and rate.</summary>
    /// <remarks>UBL asks for a line or an allowance or charge of the category and rate; CII compares exactly and sums the lines and allowances and charges each rounded.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS08(RuleInput input) =>
        input.IsCii
            ? CiiTaxableAmountsPerRate(input, CiiBreakdownCodeContexts(input, StandardRated, underVat: false).Select(context => (context, context.Element.Parent!)), StandardRated)
            : UblTaxableAmountsPerRate(input, StandardRated, rateMustBeUsed: true);

    /// <summary>BR-Z-08: the taxable amount of a breakdown zero rated (Z) is the sum of the lines, allowances and charges of the category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ08(RuleInput input) => TaxableAmounts(input, ZeroRated, ciiUnderVat: false);

    /// <summary>BR-E-08: the taxable amount of a breakdown exempt from VAT (E) is the sum of the lines, allowances and charges of the category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE08(RuleInput input) => TaxableAmounts(input, Exempt);

    /// <summary>BR-AE-08: the taxable amount of a breakdown under reverse charge (AE) is the sum of the lines, allowances and charges of the category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe08(RuleInput input) => TaxableAmounts(input, ReverseCharge);

    /// <summary>BR-IC-08: the taxable amount of a breakdown of intra-community supply (K) is the sum of the lines, allowances and charges of the category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc08(RuleInput input) => TaxableAmounts(input, IntraCommunity);

    /// <summary>BR-IG-08: for every VAT rate of a breakdown of the rule's category, the taxable amount is, within one unit, the sum of the lines, allowances and charges of the category and rate: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <remarks>CII reads the rate and the taxable amount from the settlement rather than from the breakdown, finds no rate there, and so never reports the rule.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg08(RuleInput input) => CanaryOrCeutaTaxableAmounts(input, IgRuleCategory(input));

    /// <summary>BR-IP-08: for every VAT rate of a breakdown of the rule's category, the taxable amount is, within one unit, the sum of the lines, allowances and charges of the category and rate: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <remarks>CII reads the rate and the taxable amount from the settlement rather than from the breakdown, finds no rate there, and so never reports the rule.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp08(RuleInput input) => CanaryOrCeutaTaxableAmounts(input, IpRuleCategory(input));

    /// <summary>BR-G-08: the taxable amount of a breakdown of export outside the EU (G) is the sum of the lines, allowances and charges of the category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG08(RuleInput input) => TaxableAmounts(input, Export);

    /// <summary>BR-O-08: the taxable amount of a breakdown not subject to VAT (O) is the sum of the lines, allowances and charges of the category.</summary>
    /// <remarks>CII compares exactly rather than within one unit.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO08(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return UblTaxableAmounts(input, NotSubject);
        }

        var total = CiiCategoryTotal(input, taxes => HasCiiCode(taxes, NotSubject));

        return CiiBreakdownContexts(input, NotSubject)
            .Where(context => !AreEqual(Decimal(context.Element.Element(Ram + "BasisAmount")), total))
            .Select(context => context.PathTo("taxableAmount"));
    }

    /// <summary>BR-S-09: the tax amount of a breakdown standard rated (S) is, within one unit, its taxable amount times its rate.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS09(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return UblTaxAmountsFromRate(input, StandardRated);
        }

        return CiiBreakdownCodeContexts(input, StandardRated, underVat: false)
            .Where(context =>
            {
                var tax = context.Element.Parent!;
                var amount = Abs(Decimal(tax.Element(Ram + "CalculatedAmount")));
                var expected = Hundredth(Round(Multiply(Abs(Decimal(tax.Element(Ram + "BasisAmount"))), Decimal(tax.Element(Ram + "RateApplicablePercent")))));

                return !(IsLess(Subtract(amount, Tolerance), expected) && IsLess(expected, Add(amount, Tolerance)));
            })
            .Select(context => context.PathTo("taxAmount"));
    }

    /// <summary>BR-Z-09: the tax amount of a breakdown zero rated (Z) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ09(RuleInput input) => ZeroTaxAmounts(input, ZeroRated, ciiUnderVat: false);

    /// <summary>BR-E-09: the tax amount of a breakdown exempt from VAT (E) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE09(RuleInput input) => ZeroTaxAmounts(input, Exempt);

    /// <summary>BR-AE-09: the tax amount of a breakdown under reverse charge (AE) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe09(RuleInput input) => ZeroTaxAmounts(input, ReverseCharge);

    /// <summary>BR-IC-09: the tax amount of a breakdown of intra-community supply (K) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc09(RuleInput input) => ZeroTaxAmounts(input, IntraCommunity);

    /// <summary>BR-IG-09: the tax amount of a breakdown of IGIC (L) is, within one unit, its taxable amount times its rate; CII tests nothing.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg09(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii ? [] : UblTaxAmountsFromRate(input, Igic);
    }

    /// <summary>BR-IP-09: the tax amount of a breakdown of IPSI (M) is, within one unit, its taxable amount times its rate; CII tests nothing.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp09(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii ? [] : UblTaxAmountsFromRate(input, Ipsi);
    }

    /// <summary>BR-G-09: the tax amount of a breakdown of export outside the EU (G) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG09(RuleInput input) => ZeroTaxAmounts(input, Export);

    /// <summary>BR-O-09: the tax amount of a breakdown not subject to VAT (O) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO09(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? CiiBreakdownContexts(input, NotSubject)
                .Where(context => !AnyEqualsAsDouble(context.Element.Elements(Ram + "CalculatedAmount"), 0m))
                .Select(context => context.PathTo("taxAmount"))
            : UblZeroTaxAmounts(input, NotSubject);
    }

    /// <summary>
    /// The rules BR-x-08 of Z, E, AE, K and G: UBL compares the taxable
    /// amount exactly with the unrounded sum, and asks for a line of the
    /// document's kind; CII compares within one unit with the rounded sums.
    /// </summary>
    private static IEnumerable<string> TaxableAmounts(RuleInput input, string code, bool ciiUnderVat = true)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!input.IsCii)
        {
            return UblTaxableAmounts(input, code);
        }

        var total = CiiCategoryTotal(input, taxes => HasCiiCode(taxes, code));

        return CiiBreakdownCodeContexts(input, code, ciiUnderVat)
            .Where(context =>
            {
                var basis = context.Element.Parent!.Element(Ram + "BasisAmount");

                return !(IsLess(Subtract(Decimal(basis), Tolerance), total) && IsGreaterAsDouble(Double(basis) + (double)Tolerance, total));
            })
            .Select(context => context.PathTo("taxableAmount"));
    }

    /// <summary>BR-IG-08 and BR-IP-08: UBL per rate within one unit; CII per rate exactly, read from the settlement above each breakdown.</summary>
    private static IEnumerable<string> CanaryOrCeutaTaxableAmounts(RuleInput input, string code)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? CiiTaxableAmountsPerRate(input, CiiBreakdownContexts(input, code).Select(context => (context, context.Element.Parent!)), code)
            : UblTaxableAmountsPerRate(input, code, rateMustBeUsed: false);
    }

    /// <summary>The rules BR-x-09 that ask for a tax amount of 0: UBL casts it to xs:decimal, CII compares it as a number.</summary>
    private static IEnumerable<string> ZeroTaxAmounts(RuleInput input, string code, bool ciiUnderVat = true)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.IsCii
            ? CiiBreakdownCodeContexts(input, code, ciiUnderVat)
                .Where(context => !AnyEqualsAsDouble(context.Element.Parent!.Elements(Ram + "CalculatedAmount"), 0m))
                .Select(context => context.PathTo("taxAmount"))
            : UblZeroTaxAmounts(input, code);
    }

    /// <summary>The UBL breakdowns of the category whose taxable amount is not exactly the sum of the lines, allowances and charges of the category, for an invoice or for a credit note.</summary>
    private static IEnumerable<string> UblTaxableAmounts(RuleInput input, string code)
    {
        bool OfCategory(IEnumerable<XElement> categories) => categories.Any(category => NormalizeSpace(category.Element(Cbc + "ID")?.Value) == code);

        return UblBreakdownContexts(input, code)
            .Where(context =>
            {
                var taxable = Decimal(context.Element.Parent!.Element(Cbc + "TaxableAmount"));
                bool AddsUp(string line) => input.Root.Descendants(Cac + line).Any() && AreEqual(taxable, UblCategoryTotal(input, line, OfCategory));

                return !(AddsUp(UblInvoiceLine) || AddsUp(UblCreditNoteLine));
            })
            .Select(context => context.PathTo("taxableAmount"));
    }

    /// <summary>
    /// The UBL breakdowns of the category whose taxable amount is not, for
    /// their rate and within one unit, the sum of the lines, allowances and
    /// charges of the category and rate. A breakdown without a rate holds.
    /// With <paramref name="rateMustBeUsed"/>, a line or an allowance or
    /// charge of the category and rate must exist; otherwise any line of the
    /// document's kind.
    /// </summary>
    private static IEnumerable<string> UblTaxableAmountsPerRate(RuleInput input, string code, bool rateMustBeUsed) =>
        UblBreakdownContexts(input, code)
            .Where(context =>
            {
                if (Decimal(context.Element.Element(Cbc + "Percent")) is not { } rate)
                {
                    return false;
                }

                bool OfCategoryAndRate(IEnumerable<XElement> categories)
                {
                    var list = categories.ToList();

                    return list.Any(category => NormalizeSpace(category.Element(Cbc + "ID")?.Value) == code)
                        && list.Any(category => AreEqual(Decimal(category.Element(Cbc + "Percent")), rate));
                }

                var taxable = Double(context.Element.Parent!.Element(Cbc + "TaxableAmount"));
                bool IsUsed(string line) => rateMustBeUsed
                    ? input.Root.Descendants(Cac + line).Any(entry => OfCategoryAndRate(entry.Elements(Cac + "Item").Elements(Cac + "ClassifiedTaxCategory")))
                        || input.Root.Descendants(Cac + "AllowanceCharge").Any(entry => OfCategoryAndRate(entry.Elements(Cac + "TaxCategory")))
                    : input.Root.Descendants(Cac + line).Any();
                bool AddsUp(string line)
                {
                    var total = UblCategoryTotal(input, line, OfCategoryAndRate);

                    return IsUsed(line) && IsLessExactly(taxable - (double)Tolerance, total) && IsGreaterExactly(taxable + (double)Tolerance, total);
                }

                return !(AddsUp(UblInvoiceLine) || AddsUp(UblCreditNoteLine));
            })
            .Select(context => context.PathTo("taxableAmount"));

    /// <summary>The UBL breakdowns of the category whose tax amount is not, within one unit, the taxable amount times the rate, rounded to two decimals.</summary>
    private static IEnumerable<string> UblTaxAmountsFromRate(RuleInput input, string code) =>
        UblBreakdownContexts(input, code)
            .Where(context =>
            {
                var subtotal = context.Element.Parent!;
                var amount = Abs(Decimal(subtotal.Element(Cbc + "TaxAmount")));
                var expected = RoundToCents(Multiply(Abs(Decimal(subtotal.Element(Cbc + "TaxableAmount"))), Hundredth(Decimal(context.Element.Element(Cbc + "Percent")))));

                return !(IsLess(Subtract(amount, Tolerance), expected) && IsLess(expected, Add(amount, Tolerance)));
            })
            .Select(context => context.PathTo("taxAmount"));

    /// <summary>The UBL breakdowns of the category whose tax amount, cast to xs:decimal, is not 0.</summary>
    private static IEnumerable<string> UblZeroTaxAmounts(RuleInput input, string code) =>
        UblBreakdownContexts(input, code)
            .Where(context => !AreEqual(Decimal(context.Element.Parent!.Element(Cbc + "TaxAmount")), 0m))
            .Select(context => context.PathTo("taxAmount"));

    /// <summary>
    /// The CII breakdowns whose taxable amount is not, for every rate, exactly
    /// the rounded sums of the lines, allowances and charges of the category
    /// and rate. The rate and the taxable amount are read from the element
    /// paired with each context, as the schematron's <c>..</c> does.
    /// </summary>
    private static IEnumerable<string> CiiTaxableAmountsPerRate(RuleInput input, IEnumerable<(RuleContext Context, XElement Base)> contexts, string code) =>
        contexts
            .Where(entry =>
            {
                var taxable = Decimal(entry.Base.Element(Ram + "BasisAmount"));

                return entry.Base.Elements(Ram + "RateApplicablePercent").Select(Decimal).OfType<decimal>().Any(rate =>
                    !AreEqual(taxable, CiiCategoryTotal(input, taxes =>
                    {
                        var list = taxes.ToList();

                        return HasCiiCode(list, code) && list.Elements(Ram + "RateApplicablePercent").Any(value => AreEqual(Decimal(value), rate));
                    })));
            })
            .Select(entry => entry.Context.PathTo("taxableAmount"));

    /// <summary>The unrounded sum of the UBL lines of the kind and the document level charges, less the allowances, whose categories <paramref name="match"/> selects.</summary>
    private static decimal? UblCategoryTotal(RuleInput input, string line, Func<IEnumerable<XElement>, bool> match)
    {
        var lines = input.Root.Elements(Cac + line)
            .Where(entry => match(entry.Elements(Cac + "Item").Elements(Cac + "ClassifiedTaxCategory")))
            .Elements(Cbc + "LineExtensionAmount");
        var entries = input.Root.Elements(Cac + "AllowanceCharge").Where(entry => match(entry.Elements(Cac + "TaxCategory"))).ToList();

        IEnumerable<XElement> Amounts(bool isCharge) => entries
            .Where(entry => entry.Elements(Cbc + "ChargeIndicator").Any(indicator => IsBoolean(indicator, isCharge)))
            .Elements(Cbc + "Amount");

        return Subtract(Add(Sum(lines), Sum(Amounts(isCharge: true))), Sum(Amounts(isCharge: false)));
    }

    /// <summary>The CII line totals and the header charges, less the header allowances, whose trade taxes <paramref name="match"/> selects, each of the three sums rounded to two decimals.</summary>
    private static decimal? CiiCategoryTotal(RuleInput input, Func<IEnumerable<XElement>, bool> match)
    {
        var lines = input.Lines.Elements(Ram + "SpecifiedLineTradeSettlement")
            .Where(settlement => match(settlement.Elements(Ram + "ApplicableTradeTax")))
            .Elements(Ram + "SpecifiedTradeSettlementLineMonetarySummation")
            .Elements(Ram + "LineTotalAmount");
        var entries = (RuleContexts.HeaderSettlement(input)?.Elements(Ram + "SpecifiedTradeAllowanceCharge") ?? [])
            .Where(entry => match(entry.Elements(Ram + "CategoryTradeTax")))
            .ToList();

        // The first actual amount of each entry, as xs:decimal(ram:ActualAmount[1]) takes it.
        IEnumerable<XElement> Amounts(bool isCharge) => entries
            .Where(entry => entry.Elements(Ram + "ChargeIndicator").Elements(Udt + "Indicator").Any(indicator => IsBoolean(indicator, isCharge)))
            .Select(entry => entry.Element(Ram + "ActualAmount"))
            .OfType<XElement>();

        return Subtract(Add(RoundToCents(Sum(lines)), RoundToCents(Sum(Amounts(isCharge: true)))), RoundToCents(Sum(Amounts(isCharge: false))));
    }

    /// <summary>Whether any of the CII trade taxes carries <paramref name="code"/>, exactly.</summary>
    private static bool HasCiiCode(IEnumerable<XElement> taxes, string code) => taxes.Any(tax => HasCiiCode(tax, code));
}
