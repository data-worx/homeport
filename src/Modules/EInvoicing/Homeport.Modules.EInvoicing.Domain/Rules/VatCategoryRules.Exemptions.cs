// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules on the exemption reason of a VAT breakdown
/// (BR-x-10): a category exempt from VAT, or outside it, gives a reason
/// text (BT-120) or code (BT-121); a category that is taxed gives none.
/// </summary>
public static partial class VatCategoryRules
{
    /// <summary>BR-S-10: a breakdown standard rated (S) carries no exemption reason.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS10(RuleInput input) => Exemptions(input, StandardRated, required: false, ciiUnderVat: false);

    /// <summary>BR-Z-10: a breakdown zero rated (Z) carries no exemption reason.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ10(RuleInput input) => Exemptions(input, ZeroRated, required: false, ciiUnderVat: false);

    /// <summary>BR-E-10: a breakdown exempt from VAT (E) carries an exemption reason text or code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE10(RuleInput input) => Exemptions(input, Exempt, required: true);

    /// <summary>BR-AE-10: a breakdown under reverse charge (AE) carries an exemption reason text or code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe10(RuleInput input) => Exemptions(input, ReverseCharge, required: true);

    /// <summary>BR-IC-10: a breakdown of intra-community supply (K) carries an exemption reason text or code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc10(RuleInput input) => Exemptions(input, IntraCommunity, required: true);

    /// <summary>BR-IG-10: a breakdown of the rule's category carries no exemption reason: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg10(RuleInput input) => Exemptions(input, IgRuleCategory(input), required: false);

    /// <summary>BR-IP-10: a breakdown of the rule's category carries no exemption reason: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp10(RuleInput input) => Exemptions(input, IpRuleCategory(input), required: false);

    /// <summary>BR-G-10: a breakdown of export outside the EU (G) carries an exemption reason text or code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG10(RuleInput input) => Exemptions(input, Export, required: true);

    /// <summary>BR-O-10: a breakdown not subject to VAT (O) carries an exemption reason text or code.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO10(RuleInput input) => Exemptions(input, NotSubject, required: true);

    /// <summary>
    /// The breakdowns of the category that carry an exemption reason where
    /// none is <paramref name="required"/>, or none where one is. UBL reads
    /// the reason from the tax category, CII from the trade tax; CII's rules
    /// of L, M and O match the trade tax, the others its category code,
    /// under VAT unless <paramref name="ciiUnderVat"/> says otherwise.
    /// </summary>
    private static IEnumerable<string> Exemptions(RuleInput input, string code, bool required, bool ciiUnderVat = true)
    {
        ArgumentNullException.ThrowIfNull(input);

        IEnumerable<(RuleContext Context, XElement Holder)> breakdowns = !input.IsCii
            ? UblBreakdownContexts(input, code).Select(context => (context, context.Element))
            : code is Igic or Ipsi or NotSubject
                ? CiiBreakdownContexts(input, code).Select(context => (context, context.Element))
                : CiiBreakdownCodeContexts(input, code, ciiUnderVat).Select(context => (context, context.Element.Parent!));
        var (reason, reasonCode) = input.IsCii
            ? (Ram + "ExemptionReason", Ram + "ExemptionReasonCode")
            : (Cbc + "TaxExemptionReason", Cbc + "TaxExemptionReasonCode");

        return breakdowns
            .Where(entry => (entry.Holder.Elements(reason).Any() || entry.Holder.Elements(reasonCode).Any()) != required)
            .Select(entry => entry.Context.PathTo("exemptionReason"));
    }
}
