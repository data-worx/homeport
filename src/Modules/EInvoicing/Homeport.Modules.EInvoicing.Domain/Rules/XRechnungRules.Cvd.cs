// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The rules of XRechnung CVD (BR-DE-CVD-nn, BR-TMP-CVD-01) for invoices
/// under the Clean Vehicles Directive: the contract and tender references,
/// and the vehicle category and clean vehicle attribute of the items.
/// </summary>
/// <remarks>
/// An item names its vehicle category as a classification identifier
/// (BT-158) of the scheme <c>CVD</c> and its clean vehicle attribute as an
/// item attribute (BT-160) named <c>cva</c>; both are compared exactly.
/// </remarks>
public static partial class XRechnungRules
{
    // The scheme of the vehicle category, and the name of the clean vehicle attribute.
    private const string CvdScheme = "CVD";
    private const string CleanVehicleAttribute = "cva";

    // The document type code (UNTDID 1001) of a tender or lot reference in CII.
    private const string TenderOrLotDocumentType = "50";

    // $CVD-VEHICLE-CATEGORY and $CVA-CODES of the schematron.
    private static readonly string[] VehicleCategories = ["M1", "M2", "M3", "N1", "N2", "N3"];
    private static readonly string[] CleanVehicleValues = ["clean", "zero-emission", "other"];

    /// <summary>BR-DE-CVD-01: the invoice carries a contract reference (BT-12).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var references = input.IsCii
            ? Path(HeaderAgreement(input), Ram, "ContractReferencedDocument", "IssuerAssignedID")
            : input.Root.Elements(Cac + "ContractDocumentReference").Elements(Cbc + "ID");

        return BrokenAt(!AnyNotBlank(references), "$.contractReference");
    }

    /// <summary>BR-DE-CVD-02: the invoice carries a tender or lot reference (BT-17).</summary>
    /// <remarks>CII takes an additional referenced document of the type 50 with an identifier.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd02(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var referenced = input.IsCii
            ? (HeaderAgreement(input)?.Elements(Ram + "AdditionalReferencedDocument") ?? [])
                .Any(document => NormalizedFirst(document.Elements(Ram + "TypeCode")) == TenderOrLotDocumentType && NormalizedFirst(document.Elements(Ram + "IssuerAssignedID")).Length > 0)
            : AnyNotBlank(input.Root.Elements(Cac + "OriginatorDocumentReference").Elements(Cbc + "ID"));

        return BrokenAt(!referenced, "$.tenderOrLotReference");
    }

    /// <summary>BR-DE-CVD-03: at least one invoice line names a vehicle category and a clean vehicle attribute.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd03(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var named = CvdItems(input).Any(item => VehicleCategoriesOf(input, item).Any() && CleanVehicleAttributesOf(input, item).Any());

        return BrokenAt(!named, "$.lines");
    }

    /// <summary>BR-DE-CVD-04: a classification identifier of the scheme CVD (BT-158) is a vehicle category M1, M2, M3, N1, N2 or N3.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd04(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return ClassificationCodes(input)
            .Where(code => NormalizeSpace(code.Attribute(ListIdAttribute)?.Value) == CvdScheme
                && !VehicleCategories.Contains(NormalizeSpace(code.Value), StringComparer.Ordinal))
            .Select(code => $"{input.LinePathOf(code)}.item.classificationIdentifiers");
    }

    /// <summary>BR-DE-CVD-05: the value (BT-161) of a clean vehicle attribute is <c>clean</c>, <c>zero-emission</c> or <c>other</c>.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd05(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var value = input.IsCii ? Ram + "Value" : Cbc + "Value";

        return CvdItems(input)
            .SelectMany(item => CleanVehicleAttributesOf(input, item))
            .Where(attribute => !CleanVehicleValues.Contains(NormalizedFirst(attribute.Elements(value)), StringComparer.Ordinal))
            .Select(attribute => $"{input.LinePathOf(attribute)}.item.attributes");
    }

    /// <summary>BR-DE-CVD-06-a: an item with a vehicle category carries exactly one clean vehicle attribute.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd06A(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return CvdItems(input)
            .Where(item => VehicleCategoriesOf(input, item).Any() && CleanVehicleAttributesOf(input, item).Count() != 1)
            .Select(item => $"{input.LinePathOf(item)}.item.attributes");
    }

    /// <summary>BR-DE-CVD-06-b: an item with a clean vehicle attribute carries exactly one vehicle category.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDeCvd06B(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return CvdItems(input)
            .Where(item => CleanVehicleAttributesOf(input, item).Any() && VehicleCategoriesOf(input, item).Count() != 1)
            .Select(item => $"{input.LinePathOf(item)}.item.classificationIdentifiers");
    }

    /// <summary>BR-TMP-CVD-01: the scheme of an item classification identifier (BT-158) is a code of UNTDID 7143 or CVD.</summary>
    /// <remarks>The schematron joins CVD and UNTDID 7143 as it joins the lists of XRechnung Extension, so a blank scheme passes.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrTmpCvd01(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var list = CodeLists.Named(CodeLists.Untdid7143XRechnungCvd);

        return ClassificationCodes(input)
            .Where(code => !IsCodedInJoinedList(code.Attribute(ListIdAttribute)?.Value, list))
            .Select(code => $"{input.LinePathOf(code)}.item.classificationIdentifiers");
    }

    /// <summary>The items of the invoice lines: UBL's <c>cac:Item</c>, CII's <c>ram:SpecifiedTradeProduct</c>.</summary>
    private static IEnumerable<XElement> CvdItems(RuleInput input) =>
        input.Lines.Elements(input.IsCii ? Ram + "SpecifiedTradeProduct" : Cac + "Item");

    /// <summary>The item classification identifiers of the invoice lines.</summary>
    private static IEnumerable<XElement> ClassificationCodes(RuleInput input) => input.IsCii
        ? CvdItems(input).Elements(Ram + "DesignatedProductClassification").Elements(Ram + "ClassCode")
        : CvdItems(input).Elements(Cac + "CommodityClassification").Elements(Cbc + "ItemClassificationCode");

    /// <summary>The classification identifiers of an item whose scheme is exactly CVD.</summary>
    private static IEnumerable<XElement> VehicleCategoriesOf(RuleInput input, XElement item) => (input.IsCii
            ? item.Elements(Ram + "DesignatedProductClassification").Elements(Ram + "ClassCode")
            : item.Elements(Cac + "CommodityClassification").Elements(Cbc + "ItemClassificationCode"))
        .Where(code => code.Attribute(ListIdAttribute)?.Value == CvdScheme);

    /// <summary>The attributes of an item whose name is exactly cva.</summary>
    private static IEnumerable<XElement> CleanVehicleAttributesOf(RuleInput input, XElement item) => input.IsCii
        ? item.Elements(Ram + "ApplicableProductCharacteristic").Where(attribute => attribute.Elements(Ram + "Description").Any(name => name.Value == CleanVehicleAttribute))
        : item.Elements(Cac + "AdditionalItemProperty").Where(attribute => attribute.Elements(Cbc + "Name").Any(name => name.Value == CleanVehicleAttribute));
}
