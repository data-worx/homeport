// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The syntax-bound rules of CII whose schematron context is an element of an
/// invoice line, or an element at any level: a referenced document, a
/// quantity, a trade tax, a date.
/// </summary>
public static partial class CiiSyntaxRules
{
    /// <summary>CII-SR-046: the item standard identifier (BT-157), where there is one, carries a scheme identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr046(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, Products(input).Where(product => product.Elements(Ram + "GlobalID").Any()
            && !product.Elements(Ram + "GlobalID").Any(id => id.Attribute(SchemeIdAttribute) is not null)));
    }

    /// <summary>CII-SR-090: the country of origin of an item (BT-159), where there is one, carries exactly one identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr090(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, Products(input).Where(product => product.Elements(Ram + "OriginTradeCountry").Any()
            && product.Elements(Ram + "OriginTradeCountry").Elements(Ram + "ID").Count() != 1));
    }

    /// <summary>
    /// CII-SR-119: the gross price of an invoice line carries only price
    /// discounts — an allowance with its amount — or no allowance or charge
    /// at all.
    /// </summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr119(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, LineAgreements(input).Where(agreement =>
        {
            var allowances = agreement.Elements(Ram + "GrossPriceProductTradePrice").Elements(Ram + "AppliedTradeAllowanceCharge").ToList();
            var indicators = allowances.Elements(Ram + "ChargeIndicator").ToList();
            var hasAmount = allowances.Elements(Ram + "ActualAmount").Any();
            var isAllowance = indicators.Any(indicator => indicator.Elements(Udt + "Indicator").Any(value => IsBoolean(value, false)));

            return !((isAllowance && hasAmount) || (indicators.Count == 0 && !hasAmount));
        }));
    }

    /// <summary>CII-SR-463: an allowance or charge carries a charge indicator.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr463(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, AllowanceCharges(input).Where(allowance => allowance.Element(Ram + "ChargeIndicator") is null));
    }

    /// <summary>CII-SR-474: the trade settlement of an invoice line carries at most one invoice line object identifier (BT-128), a referenced document of type code 130.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiSr474(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, LineSettlements(input).Where(settlement => settlement.Elements(Ram + "AdditionalReferencedDocument")
            .Count(document => NormalizeSpace(document.Element(Ram + "TypeCode")?.Value) == InvoicedObjectTypeCode) > 1));
    }

    /// <summary>CII-DT-033: a quantity carries no unit code, unless an invoiced quantity (BT-129) carries one, as the test of the schematron reads.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiDt033(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var invoicedHasUnit = LineDeliveries(input).Elements(Ram + "BilledQuantity").Any(quantity => quantity.Attribute(UnitCodeAttribute) is not null);

        return PathsOf(input, Quantities(input).Where(quantity => quantity.Attribute(UnitCodeAttribute) is not null && !invoicedHasUnit));
    }

    /// <summary>CII-DT-037: a trade tax that carries a type code carries the type code VAT, compared exactly.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiDt037(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, TradeTaxes(input).Where(tax => tax.Elements(Ram + "TypeCode").Any() && !HasTypeCode(tax, VatScheme)));
    }

    /// <summary>CII-DT-097: a date of format 102 is written as <c>YYYYMMDD</c>, with a month from 01 to 12 and a day from 01 to 31, whitespace around it allowed.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> CiiDt097(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PathsOf(input, Dates102(input).Where(date => !Date102().IsMatch(date.Value)));
    }

    /// <summary>A rule broken where a referenced document carries the child <paramref name="child"/>, unless it is <paramref name="allowed"/>.</summary>
    private static IEnumerable<string> ReferencedDocumentRule(RuleInput input, string child, Func<XElement, bool> allowed) =>
        PathsOf(input, ReferencedDocuments(input).Where(document => document.Element(Ram + child) is not null && !allowed(document)));

    /// <summary>A rule broken where a trade tax carries the child <paramref name="child"/>, unless it is <paramref name="allowed"/>.</summary>
    private static IEnumerable<string> TradeTaxRule(RuleInput input, string child, Func<XElement, bool> allowed) =>
        PathsOf(input, TradeTaxes(input).Where(tax => tax.Element(Ram + child) is not null && !allowed(tax)));

    /// <summary>Whether the referenced document is an additional referenced document of one of the type codes, as <c>self::ram:AdditionalReferencedDocument and ram:TypeCode = '…'</c> tests it.</summary>
    private static bool IsAdditional(XElement document, params string[] typeCodes) =>
        document.Name == Ram + "AdditionalReferencedDocument" && HasTypeCode(document, typeCodes);

    /// <summary>
    /// The pattern of CII-DT-097. XPath's <c>\s</c> matches four characters
    /// only and its <c>$</c> only the end of the string, so both are spelled
    /// out; <c>\d</c> matches any decimal digit in both.
    /// </summary>
    [GeneratedRegex(@"^[ \t\n\r]*(\d{4})(1[0-2]|0[1-9])(3[01]|[12][0-9]|0[1-9])[ \t\n\r]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Date102();
}
