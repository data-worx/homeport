// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class XRechnungRulesTests
{
    private const string UblCleanVehicleAttribute = "<cac:AdditionalItemProperty><cbc:Name>cva</cbc:Name><cbc:Value>clean</cbc:Value></cac:AdditionalItemProperty>";
    private const string CiiVehicleCategory = "<ram:DesignatedProductClassification><ram:ClassCode listID=\"CVD\">N1</ram:ClassCode></ram:DesignatedProductClassification>";

    /// <summary>The minimal UBL invoice for a clean vehicle: contract and tender references, and an item of the category M1 that is clean.</summary>
    private static XElement UblCvd() => RuleDocuments.Ubl()
        .With("Invoice", "<cac:OriginatorDocumentReference><cbc:ID>T-1</cbc:ID></cac:OriginatorDocumentReference><cac:ContractDocumentReference><cbc:ID>C-1</cbc:ID></cac:ContractDocumentReference>")
        .With("InvoiceLine/Item", UblCleanVehicleAttribute + "<cac:CommodityClassification><cbc:ItemClassificationCode listID=\"CVD\">M1</cbc:ItemClassificationCode></cac:CommodityClassification>");

    /// <summary>The minimal CII invoice for a clean vehicle, as <see cref="UblCvd"/>.</summary>
    private static XElement CiiCvd() => RuleDocuments.Cii()
        .With("ApplicableHeaderTradeAgreement", "<ram:ContractReferencedDocument><ram:IssuerAssignedID>C-1</ram:IssuerAssignedID></ram:ContractReferencedDocument><ram:AdditionalReferencedDocument><ram:IssuerAssignedID>T-1</ram:IssuerAssignedID><ram:TypeCode>50</ram:TypeCode></ram:AdditionalReferencedDocument>")
        .With("SpecifiedTradeProduct", "<ram:ApplicableProductCharacteristic><ram:Description>cva</ram:Description><ram:Value>zero-emission</ram:Value></ram:ApplicableProductCharacteristic>" + CiiVehicleCategory);

    public sealed class BrDeCvd01
    {
        [Fact]
        public void Holds_For_A_Contract_Reference() => Assert.Empty(XRechnungRules.BrDeCvd01(UblCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Contract_Reference() =>
            Assert.Equal(["$.contractReference"], XRechnungRules.BrDeCvd01(UblCvd().Without("ContractDocumentReference").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Contract_Reference() =>
            Assert.Equal(["$.contractReference"], XRechnungRules.BrDeCvd01(CiiCvd().Without("ContractReferencedDocument").Input()));
    }

    public sealed class BrDeCvd02
    {
        [Fact]
        public void Holds_For_A_Tender_Reference() => Assert.Empty(XRechnungRules.BrDeCvd02(CiiCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Tender_Reference() =>
            Assert.Equal(["$.tenderOrLotReference"], XRechnungRules.BrDeCvd02(UblCvd().Without("OriginatorDocumentReference").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Referenced_Document_Of_Another_Type() =>
            Assert.Equal(["$.tenderOrLotReference"], XRechnungRules.BrDeCvd02(CiiCvd().Set("AdditionalReferencedDocument/TypeCode", "916").Input()));
    }

    public sealed class BrDeCvd03
    {
        [Fact]
        public void Holds_For_A_Line_With_A_Vehicle_Category_And_Attribute() => Assert.Empty(XRechnungRules.BrDeCvd03(UblCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Invoice_Without_A_Clean_Vehicle_Attribute() =>
            Assert.Equal(["$.lines"], XRechnungRules.BrDeCvd03(UblCvd().Without("AdditionalItemProperty").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Invoice_Without_A_Vehicle_Category() =>
            Assert.Equal(["$.lines"], XRechnungRules.BrDeCvd03(CiiCvd().Without("DesignatedProductClassification").Input()));
    }

    public sealed class BrDeCvd04
    {
        [Fact]
        public void Holds_For_A_Vehicle_Category() => Assert.Empty(XRechnungRules.BrDeCvd04(CiiCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Category_Of_No_Vehicle() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrDeCvd04(UblCvd().Set("ItemClassificationCode", "L3e").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Category_Of_No_Vehicle() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrDeCvd04(CiiCvd().Set("ClassCode", "N4").Input()));
    }

    public sealed class BrDeCvd05
    {
        [Fact]
        public void Holds_For_A_Value_Of_The_List() => Assert.Empty(XRechnungRules.BrDeCvd05(CiiCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Value_Of_No_List() =>
            Assert.Equal(["$.lines[0].item.attributes"], XRechnungRules.BrDeCvd05(UblCvd().Set("AdditionalItemProperty/Value", "diesel").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Value_Of_No_List() =>
            Assert.Equal(["$.lines[0].item.attributes"], XRechnungRules.BrDeCvd05(CiiCvd().Set("ApplicableProductCharacteristic/Value", "Clean").Input()));
    }

    public sealed class BrDeCvd06A
    {
        [Fact]
        public void Holds_For_One_Clean_Vehicle_Attribute() => Assert.Empty(XRechnungRules.BrDeCvd06A(UblCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Item_With_Two_Clean_Vehicle_Attributes() =>
            Assert.Equal(["$.lines[0].item.attributes"], XRechnungRules.BrDeCvd06A(UblCvd().With("InvoiceLine/Item", UblCleanVehicleAttribute).Input()));

        [Fact]
        public void Breaks_For_A_Cii_Item_Without_A_Clean_Vehicle_Attribute() =>
            Assert.Equal(["$.lines[0].item.attributes"], XRechnungRules.BrDeCvd06A(CiiCvd().Without("ApplicableProductCharacteristic").Input()));
    }

    public sealed class BrDeCvd06B
    {
        [Fact]
        public void Holds_For_One_Vehicle_Category() => Assert.Empty(XRechnungRules.BrDeCvd06B(CiiCvd().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Item_Without_A_Vehicle_Category() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrDeCvd06B(UblCvd().Without("CommodityClassification").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Item_With_Two_Vehicle_Categories() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrDeCvd06B(CiiCvd().With("SpecifiedTradeProduct", CiiVehicleCategory).Input()));
    }

    public sealed class BrTmpCvd01
    {
        [Fact]
        public void Holds_For_The_Scheme_CVD() => Assert.Empty(XRechnungRules.BrTmpCvd01(UblCvd().Input()));

        [Fact]
        public void Holds_For_A_Blank_Scheme_As_The_Joined_List_Finds_It() =>
            Assert.Empty(XRechnungRules.BrTmpCvd01(UblCvd().SetAttribute("ItemClassificationCode", "listID", " ").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Scheme_Of_No_List() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrTmpCvd01(UblCvd().SetAttribute("ItemClassificationCode", "listID", "XX").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Scheme_Of_No_List() =>
            Assert.Equal(["$.lines[0].item.classificationIdentifiers"], XRechnungRules.BrTmpCvd01(CiiCvd().SetAttribute("ClassCode", "listID", "cvd").Input()));
    }
}
