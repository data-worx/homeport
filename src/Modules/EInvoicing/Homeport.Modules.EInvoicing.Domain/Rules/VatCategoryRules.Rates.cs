// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;
using static Homeport.Modules.EInvoicing.Domain.Rules.XPathNumbers;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules on the VAT rate of an invoice line (BR-x-05), a
/// document level allowance (BR-x-06) and a document level charge
/// (BR-x-07) of a category under VAT.
/// </summary>
/// <remarks>
/// UBL casts the rate to xs:decimal where it asks for 0 and compares it as
/// a number otherwise; CII compares it as a number throughout. Allowances
/// and charges are checked anywhere in the document, a line's included.
/// </remarks>
public static partial class VatCategoryRules
{
    /// <summary>What a rule asks of the VAT rate.</summary>
    private enum RateCondition
    {
        /// <summary>A rate greater than 0, as <c>(cbc:Percent) &gt; 0</c> compares it.</summary>
        Positive,

        /// <summary>A rate of 0 or more, as <c>(cbc:Percent) &gt;= 0</c> compares it.</summary>
        NotNegative,

        /// <summary>A rate that, cast to xs:decimal, is 0.</summary>
        ZeroAsDecimal,

        /// <summary>A rate that, compared as a number, is 0.</summary>
        ZeroAsDouble,

        /// <summary>No rate at all.</summary>
        Absent,
    }

    /// <summary>BR-S-05: the VAT rate of a line standard rated (S) is greater than 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS05(RuleInput input) => LineRates(input, StandardRated, RateCondition.Positive, RateCondition.Positive);

    /// <summary>BR-S-06: the VAT rate of a document level allowance standard rated (S) is greater than 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS06(RuleInput input) => AllowanceChargeRates(input, StandardRated, isCharge: false, RateCondition.Positive, RateCondition.Positive);

    /// <summary>BR-S-07: the VAT rate of a document level charge standard rated (S) is greater than 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS07(RuleInput input) => AllowanceChargeRates(input, StandardRated, isCharge: true, RateCondition.Positive, RateCondition.Positive);

    /// <summary>BR-Z-05: the VAT rate of a line zero rated (Z) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ05(RuleInput input) => LineRates(input, ZeroRated, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-Z-06: the VAT rate of a document level allowance zero rated (Z) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ06(RuleInput input) => AllowanceChargeRates(input, ZeroRated, isCharge: false, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-Z-07: the VAT rate of a document level charge zero rated (Z) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ07(RuleInput input) => AllowanceChargeRates(input, ZeroRated, isCharge: true, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-E-05: the VAT rate of a line exempt from VAT (E) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE05(RuleInput input) => LineRates(input, Exempt, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-E-06: the VAT rate of a document level allowance exempt from VAT (E) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE06(RuleInput input) => AllowanceChargeRates(input, Exempt, isCharge: false, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-E-07: the VAT rate of a document level charge exempt from VAT (E) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE07(RuleInput input) => AllowanceChargeRates(input, Exempt, isCharge: true, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-AE-05: the VAT rate of a line under reverse charge (AE) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe05(RuleInput input) => LineRates(input, ReverseCharge, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-AE-06: the VAT rate of a document level allowance under reverse charge (AE) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe06(RuleInput input) => AllowanceChargeRates(input, ReverseCharge, isCharge: false, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-AE-07: the VAT rate of a document level charge under reverse charge (AE) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe07(RuleInput input) => AllowanceChargeRates(input, ReverseCharge, isCharge: true, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-IC-05: the VAT rate of a line of intra-community supply (K) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc05(RuleInput input) => LineRates(input, IntraCommunity, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-IC-06: the VAT rate of a document level allowance of intra-community supply (K) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc06(RuleInput input) => AllowanceChargeRates(input, IntraCommunity, isCharge: false, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-IC-07: the VAT rate of a document level charge of intra-community supply (K) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc07(RuleInput input) => AllowanceChargeRates(input, IntraCommunity, isCharge: true, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-IG-05: the VAT rate of a line of the rule's category is 0 or more: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg05(RuleInput input) => LineRates(input, IgRuleCategory(input), RateCondition.NotNegative, RateCondition.NotNegative);

    /// <summary>BR-IG-06: the VAT rate of a document level allowance of the rule's category is 0 or more: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg06(RuleInput input) => AllowanceChargeRates(input, IgRuleCategory(input), isCharge: false, RateCondition.NotNegative, RateCondition.NotNegative);

    /// <summary>BR-IG-07: the VAT rate of a document level charge of the rule's category is 0 or more: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg07(RuleInput input) => AllowanceChargeRates(input, IgRuleCategory(input), isCharge: true, RateCondition.NotNegative, RateCondition.NotNegative);

    /// <summary>BR-IP-05: the VAT rate of a line of the rule's category is 0 or more in UBL, of IPSI (M); greater than 0 in CII, of IGIC (L).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp05(RuleInput input) => LineRates(input, IpRuleCategory(input), RateCondition.NotNegative, RateCondition.Positive);

    /// <summary>BR-IP-06: the VAT rate of a document level allowance of the rule's category is 0 or more in UBL, of IPSI (M); greater than 0 in CII, of IGIC (L).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp06(RuleInput input) => AllowanceChargeRates(input, IpRuleCategory(input), isCharge: false, RateCondition.NotNegative, RateCondition.Positive);

    /// <summary>BR-IP-07: the VAT rate of a document level charge of the rule's category is 0 or more in UBL, of IPSI (M); greater than 0 in CII, of IGIC (L).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp07(RuleInput input) => AllowanceChargeRates(input, IpRuleCategory(input), isCharge: true, RateCondition.NotNegative, RateCondition.Positive);

    /// <summary>BR-G-05: the VAT rate of a line of export outside the EU (G) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG05(RuleInput input) => LineRates(input, Export, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-G-06: the VAT rate of a document level allowance of export outside the EU (G) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG06(RuleInput input) => AllowanceChargeRates(input, Export, isCharge: false, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-G-07: the VAT rate of a document level charge of export outside the EU (G) is 0.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG07(RuleInput input) => AllowanceChargeRates(input, Export, isCharge: true, RateCondition.ZeroAsDecimal, RateCondition.ZeroAsDouble);

    /// <summary>BR-O-05: a line not subject to VAT (O) carries no VAT rate.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO05(RuleInput input) => LineRates(input, NotSubject, RateCondition.Absent, RateCondition.Absent);

    /// <summary>BR-O-06: a document level allowance not subject to VAT (O) carries no VAT rate.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO06(RuleInput input) => AllowanceChargeRates(input, NotSubject, isCharge: false, RateCondition.Absent, RateCondition.Absent);

    /// <summary>BR-O-07: a document level charge not subject to VAT (O) carries no VAT rate.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO07(RuleInput input) => AllowanceChargeRates(input, NotSubject, isCharge: true, RateCondition.Absent, RateCondition.Absent);

    /// <summary>The rates of the lines of the category under VAT that do not meet the condition of the invoice's syntax.</summary>
    private static IEnumerable<string> LineRates(RuleInput input, string code, RateCondition ubl, RateCondition cii)
    {
        ArgumentNullException.ThrowIfNull(input);

        return Rates(input, input.IsCii ? CiiLineContexts(input, code) : UblLineContexts(input, code), input.IsCii ? cii : ubl);
    }

    /// <summary>The rates of the allowances or charges of the category under VAT that do not meet the condition of the invoice's syntax.</summary>
    private static IEnumerable<string> AllowanceChargeRates(RuleInput input, string code, bool isCharge, RateCondition ubl, RateCondition cii)
    {
        ArgumentNullException.ThrowIfNull(input);

        return Rates(input, AllowanceChargeContexts(input, isCharge, code), input.IsCii ? cii : ubl);
    }

    /// <summary>The paths of the rates of the contexts that do not meet <paramref name="condition"/>.</summary>
    private static IEnumerable<string> Rates(RuleInput input, IEnumerable<RuleContext> contexts, RateCondition condition)
    {
        var rate = input.IsCii ? Ram + "RateApplicablePercent" : Cbc + "Percent";

        return contexts
            .Where(context => !Meets([.. context.Element.Elements(rate)], condition))
            .Select(context => context.PathTo("vatRate"));
    }

    /// <summary>Whether the rates of one category meet <paramref name="condition"/>.</summary>
    private static bool Meets(IReadOnlyList<XElement> rates, RateCondition condition) => condition switch
    {
        RateCondition.Positive => AnyIsPositive(rates),
        RateCondition.NotNegative => AnyIsNotNegative(rates),
        RateCondition.ZeroAsDecimal => AreEqual(Decimal(rates.FirstOrDefault()), 0m),
        RateCondition.ZeroAsDouble => AnyEqualsAsDouble(rates, 0m),
        RateCondition.Absent => rates.Count == 0,
        _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, "The rate condition is unknown."),
    };
}
