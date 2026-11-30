// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The syntax-bound rules of EN 16931 for UBL — UBL-CR-nnn, UBL-SR-nn and
/// UBL-DT-nn — as the EN 16931 validation artefacts test them, each of which
/// returns the JSON path of every place the invoice breaks it.
/// </summary>
/// <remarks>
/// The rules are checked in the document, since they concern the UBL
/// elements rather than the semantic model, and return nothing for a CII
/// invoice. The rules that forbid an element or an attribute EN 16931 does
/// not use are a table of element paths, checked alike; every other rule is
/// a method of its own, following the context and the test of its
/// schematron. A rule whose schematron context is the root element reports
/// once, at the place of its first occurrence; a rule with another context
/// reports once per element it is broken on.
/// </remarks>
public static partial class UblSyntaxRules
{
    /// <summary>The namespace of UBL's extension components.</summary>
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

    /// <summary>Every syntax-bound rule of UBL, by its identifier.</summary>
    public static IReadOnlyDictionary<string, Func<RuleInput, IEnumerable<string>>> All { get; } =
        Structural.Concat(Forbidden).ToDictionary(StringComparer.Ordinal);

    /// <summary>The invoice lines or credit note lines of the document, as <c>cac:InvoiceLine | cac:CreditNoteLine</c> selects them below the root.</summary>
    private static IEnumerable<XElement> LineElements(RuleInput input) =>
        input.Root.Elements().Where(element => element.Name == Cac + "InvoiceLine" || element.Name == Cac + "CreditNoteLine");

    /// <summary>The elements reached from <paramref name="from"/> through the children named by <paramref name="path"/>.</summary>
    private static IEnumerable<XElement> Follow(IEnumerable<XElement> from, IEnumerable<XName> path) =>
        path.Aggregate(from, (elements, name) => elements.Elements(name));

    /// <summary>The elements reached from the root through the children named by <paramref name="path"/>.</summary>
    private static IEnumerable<XElement> FromRoot(RuleInput input, params XName[] path) => Follow([input.Root], path);

    /// <summary>The JSON path of the first of <paramref name="elements"/>, as one finding; none when there is none or the invoice is CII.</summary>
    private static IEnumerable<string> FirstOf(RuleInput input, IEnumerable<XElement> elements) =>
        !input.IsCii && elements.FirstOrDefault() is { } first ? [CodeListRules.PartyPathOf(input, first)] : [];

    /// <summary><paramref name="path"/> as one finding when <paramref name="broken"/>, else none.</summary>
    private static string[] BrokenAt(bool broken, string path) => broken ? [path] : [];

    /// <summary>The upper case of the element's value as XPath's <c>upper-case</c> returns it; empty for none.</summary>
    private static string UpperCase(XElement? element) => element?.Value.ToUpperInvariant() ?? string.Empty;

    /// <summary>The upper case of the attribute's value as XPath's <c>upper-case</c> returns it; empty for none.</summary>
    private static string UpperCase(XAttribute? attribute) => attribute?.Value.ToUpperInvariant() ?? string.Empty;

    /// <summary>Whether a value of <paramref name="first"/> differs from a value of <paramref name="second"/>, as a general comparison <c>!=</c> of untyped values tests it.</summary>
    /// <remarks>An empty side makes the comparison false.</remarks>
    private static bool AnyDiffers(IEnumerable<XElement> first, IEnumerable<XElement> second)
    {
        var others = second.Select(element => element.Value).ToList();

        return first.Any(element => others.Any(other => !string.Equals(element.Value, other, StringComparison.Ordinal)));
    }
}
