// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The rules of XRechnung — BR-DE-nn, BR-TMP-nn, BR-DEX-nn of XRechnung
/// Extension and BR-DE-CVD-nn of XRechnung CVD — as the XRechnung schematron
/// tests them, one method per rule, which returns the JSON path of every
/// place the invoice breaks it.
/// </summary>
/// <remarks>
/// The rules are checked in the document: the schematron of UBL and of CII
/// test most of them on elements the model gathers or leaves out, and
/// several exist in one syntax only. Each method follows each syntax's own
/// test and returns nothing for a syntax whose schematron has no such rule.
/// Which rule set a rule is checked under is the rule catalog's concern,
/// not the method's.
/// </remarks>
public static partial class XRechnungRules
{
    /// <summary>The specification identifier of XRechnung 3.0, <c>$XR-CIUS-ID</c> of the schematron.</summary>
    internal const string CiusId = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0";

    /// <summary>The specification identifier of XRechnung Extension 3.0, <c>$XR-EXTENSION-ID</c> of the schematron.</summary>
    internal const string ExtensionId = CiusId + "#conformant#urn:xeinkauf.de:kosit:extension:xrechnung_3.0";

    /// <summary>The specification identifier of XRechnung CVD 0.9, <c>$XR-CVD-ID</c> of the schematron.</summary>
    internal const string CvdId = CiusId + "#compliant#urn:xeinkauf.de:kosit:xrechnung:cvd_0.9";

    /// <summary>The path of the payment instructions (BG-16).</summary>
    private const string PaymentInstructionsPath = "$.paymentInstructions";

    /// <summary>Every rule of XRechnung, by its identifier.</summary>
    public static IReadOnlyDictionary<string, Func<RuleInput, IEnumerable<string>>> All { get; } =
        new Dictionary<string, Func<RuleInput, IEnumerable<string>>>(StringComparer.Ordinal)
        {
            ["BR-DE-1"] = BrDe1,
            ["BR-DE-2"] = BrDe2,
            ["BR-DE-3"] = BrDe3,
            ["BR-DE-4"] = BrDe4,
            ["BR-DE-5"] = BrDe5,
            ["BR-DE-6"] = BrDe6,
            ["BR-DE-7"] = BrDe7,
            ["BR-DE-8"] = BrDe8,
            ["BR-DE-9"] = BrDe9,
            ["BR-DE-10"] = BrDe10,
            ["BR-DE-11"] = BrDe11,
            ["BR-DE-14"] = BrDe14,
            ["BR-DE-15"] = BrDe15,
            ["BR-DE-16"] = BrDe16,
            ["BR-DE-17"] = BrDe17,
            ["BR-DE-18"] = BrDe18,
            ["BR-DE-19"] = BrDe19,
            ["BR-DE-20"] = BrDe20,
            ["BR-DE-21"] = BrDe21,
            ["BR-DE-22"] = BrDe22,
            ["BR-DE-23-a"] = BrDe23A,
            ["BR-DE-23-b"] = BrDe23B,
            ["BR-DE-24-a"] = BrDe24A,
            ["BR-DE-24-b"] = BrDe24B,
            ["BR-DE-25-a"] = BrDe25A,
            ["BR-DE-25-b"] = BrDe25B,
            ["BR-DE-26"] = BrDe26,
            ["BR-DE-27"] = BrDe27,
            ["BR-DE-28"] = BrDe28,
            ["BR-DE-30"] = BrDe30,
            ["BR-DE-31"] = BrDe31,
            ["BR-DE-TMP-32"] = BrDeTmp32,
            ["BR-TMP-2"] = BrTmp2,
            ["BR-TMP-3"] = BrTmp3,
            ["BR-TMP-4"] = BrTmp4,
            ["BR-TMP-5"] = BrTmp5,
            ["BR-TMP-6"] = BrTmp6,
            ["BR-TMP-7"] = BrTmp7,
            ["BR-DEX-01"] = BrDex01,
            ["BR-DEX-02"] = BrDex02,
            ["BR-DEX-03"] = BrDex03,
            ["BR-DEX-04"] = BrDex04,
            ["BR-DEX-05"] = BrDex05,
            ["BR-DEX-06"] = BrDex06,
            ["BR-DEX-07"] = BrDex07,
            ["BR-DEX-08"] = BrDex08,
            ["BR-DEX-09"] = BrDex09,
            ["BR-DEX-10"] = BrDex10,
            ["BR-DEX-11"] = BrDex11,
            ["BR-DEX-12"] = BrDex12,
            ["BR-DEX-13"] = BrDex13,
            ["BR-DEX-14"] = BrDex14,
            ["BR-DEX-15"] = BrDex15,
            ["BR-DE-CVD-01"] = BrDeCvd01,
            ["BR-DE-CVD-02"] = BrDeCvd02,
            ["BR-DE-CVD-03"] = BrDeCvd03,
            ["BR-DE-CVD-04"] = BrDeCvd04,
            ["BR-DE-CVD-05"] = BrDeCvd05,
            ["BR-DE-CVD-06-a"] = BrDeCvd06A,
            ["BR-DE-CVD-06-b"] = BrDeCvd06B,
            ["BR-TMP-CVD-01"] = BrTmpCvd01,
        };

    /// <summary>The path, when the rule is broken; nothing when it holds.</summary>
    private static string[] BrokenAt(bool broken, string path) => broken ? [path] : [];

    /// <summary>The CII supply chain trade transaction.</summary>
    private static XElement? Transaction(RuleInput input) => input.Root.Element(Rsm + "SupplyChainTradeTransaction");

    /// <summary>The CII header trade agreement, where the parties and the references lie.</summary>
    private static XElement? HeaderAgreement(RuleInput input) => Transaction(input)?.Element(Ram + "ApplicableHeaderTradeAgreement");

    /// <summary>The CII header trade delivery.</summary>
    private static XElement? HeaderDelivery(RuleInput input) => Transaction(input)?.Element(Ram + "ApplicableHeaderTradeDelivery");

    /// <summary>The CII header trade settlement.</summary>
    private static XElement? HeaderSettlement(RuleInput input) => RuleContexts.HeaderSettlement(input);

    /// <summary>The children of <paramref name="parent"/> by a path of local names in the namespace <paramref name="ns"/>, as an XPath of child steps selects them.</summary>
    private static IEnumerable<XElement> Path(XElement? parent, XNamespace ns, params string[] steps) =>
        steps.Aggregate(parent is null ? [] : new[] { parent }.AsEnumerable(), (elements, step) => elements.Elements(ns + step));

    /// <summary>Whether any of the elements is not blank, as a predicate <c>[boolean(normalize-space(.))]</c> tests a sequence.</summary>
    private static bool AnyNotBlank(IEnumerable<XElement> elements) => elements.Any(element => !IsBlank(element));

    /// <summary>The value as XPath's <c>normalize-space</c> returns it for the first of the elements; empty for none.</summary>
    private static string NormalizedFirst(IEnumerable<XElement> elements) => NormalizeSpace(elements.FirstOrDefault()?.Value);
}
