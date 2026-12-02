// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class CiiSyntaxRulesTests
{
    /// <summary>The context of a rule, as the tests place it in the minimal CII invoice.</summary>
    public enum CiiContext
    {
        /// <summary>The root element.</summary>
        Root,

        /// <summary>The document context.</summary>
        DocumentContext,

        /// <summary>The document header.</summary>
        Document,

        /// <summary>A note of the document header.</summary>
        DocumentNotes,

        /// <summary>The line document of the invoice line.</summary>
        LineDocuments,

        /// <summary>The item of the invoice line.</summary>
        Products,

        /// <summary>An item attribute of the invoice line.</summary>
        ProductCharacteristics,

        /// <summary>The trade agreement of the invoice line.</summary>
        LineAgreements,

        /// <summary>The trade delivery of the invoice line.</summary>
        LineDeliveries,

        /// <summary>The trade settlement of the invoice line.</summary>
        LineSettlements,

        /// <summary>The VAT category code of the invoice line.</summary>
        LineTaxCategoryCodes,

        /// <summary>The header trade agreement.</summary>
        HeaderAgreements,

        /// <summary>An additional referenced document of the header trade agreement.</summary>
        HeaderAdditionalDocuments,

        /// <summary>An attached document.</summary>
        HeaderAttachments,

        /// <summary>The header trade delivery.</summary>
        HeaderDeliveries,

        /// <summary>The header trade settlement.</summary>
        HeaderSettlements,

        /// <summary>The document totals.</summary>
        HeaderSummations,

        /// <summary>The payment means.</summary>
        PaymentMeans,

        /// <summary>A document level allowance or charge.</summary>
        AllowanceCharges,

        /// <summary>An allowance or charge of the invoice line's gross price.</summary>
        PriceAllowances,

        /// <summary>The specification identifier's context parameter.</summary>
        DocumentContextParameters,

        /// <summary>The seller's VAT identifier.</summary>
        Identifiers,

        /// <summary>The invoice number.</summary>
        NamedIdentifiers,

        /// <summary>The payment means type code.</summary>
        TypeCodes,

        /// <summary>The invoice type code.</summary>
        InvoiceTypeCode,

        /// <summary>A buyer order referenced document.</summary>
        ReferencedDocuments,

        /// <summary>The invoice line's net price.</summary>
        Amounts,

        /// <summary>The invoiced quantity.</summary>
        Quantities,

        /// <summary>The VAT breakdown.</summary>
        TradeTaxes,

        /// <summary>A billing period of the header.</summary>
        BillingPeriods,

        /// <summary>The seller's postal address.</summary>
        PostalAddresses,
    }

    /// <summary>
    /// The rules of the validation artefacts, tag validation-1.3.17, whose
    /// test is <c>not(path)</c>, each with its context and the path it
    /// forbids: prefixed steps separated by <c>/</c>, an attribute after
    /// <c>@</c>.
    /// </summary>
    public static TheoryData<string, CiiContext, string> ForbiddenPaths { get; } = new()
    {
        { "CII-SR-001", CiiContext.DocumentContext, "ram:SpecifiedTransactionID" },
        { "CII-SR-002", CiiContext.DocumentContext, "ram:TestIndicator" },
        { "CII-SR-04", CiiContext.DocumentContextParameters, "ram:Value" },
        { "CII-SR-05", CiiContext.DocumentContextParameters, "ram:SpecifiedDocumentVersion" },
        { "CII-SR-006", CiiContext.DocumentContext, "ram:BIMSpecifiedDocumentContextParameter" },
        { "CII-SR-007", CiiContext.DocumentContext, "ram:ScenarioSpecifiedDocumentContextParameter" },
        { "CII-SR-008", CiiContext.DocumentContext, "ram:ApplicationSpecifiedDocumentContextParameter" },
        { "CII-SR-011", CiiContext.DocumentContext, "ram:SubsetSpecifiedDocumentContextParameter" },
        { "CII-SR-012", CiiContext.DocumentContext, "ram:MessageStandardSpecifiedDocumentContextParameter" },
        { "CII-SR-013", CiiContext.Document, "ram:Name" },
        { "CII-SR-015", CiiContext.Document, "ram:IssueDateTime/udt:DateTime" },
        { "CII-SR-016", CiiContext.Document, "ram:CopyIndicator" },
        { "CII-SR-017", CiiContext.Document, "ram:Purpose" },
        { "CII-SR-018", CiiContext.Document, "ram:ControlRequirementIndicator" },
        { "CII-SR-019", CiiContext.Document, "ram:LanguageID" },
        { "CII-SR-020", CiiContext.Document, "ram:PurposeCode" },
        { "CII-SR-021", CiiContext.Document, "ram:RevisionDateTime" },
        { "CII-SR-022", CiiContext.Document, "ram:VersionID" },
        { "CII-SR-023", CiiContext.Document, "ram:GlobalID" },
        { "CII-SR-024", CiiContext.Document, "ram:RevisionID" },
        { "CII-SR-025", CiiContext.Document, "ram:PreviousRevisionID" },
        { "CII-SR-026", CiiContext.Document, "ram:CategoryCode" },
        { "CII-SR-027", CiiContext.Document, "ram:IncludedNote/ram:Subject" },
        { "CII-SR-028", CiiContext.Document, "ram:IncludedNote/ram:ContentCode" },
        { "CII-SR-032", CiiContext.Document, "ram:IncludedNote/ram:ID" },
        { "CII-SR-033", CiiContext.Document, "ram:EffectiveSpecifiedPeriod" },
        { "CII-SR-034", CiiContext.Document, "ram:IssuerTradeParty" },
        { "CII-SR-035", CiiContext.LineDocuments, "ram:DescriptionCode" },
        { "CII-SR-036", CiiContext.LineDocuments, "ram:ParentLineID" },
        { "CII-SR-037", CiiContext.LineDocuments, "ram:LineStatusCode" },
        { "CII-SR-038", CiiContext.LineDocuments, "ram:LineStatusReasonCode" },
        { "CII-SR-045", CiiContext.Products, "ram:ID" },
        { "CII-SR-048", CiiContext.Products, "ram:ManufacturerAssignedID" },
        { "CII-SR-049", CiiContext.Products, "ram:TradeName" },
        { "CII-SR-050", CiiContext.Products, "ram:TypeCode" },
        { "CII-SR-051", CiiContext.Products, "ram:NetWeightMeasure" },
        { "CII-SR-052", CiiContext.Products, "ram:GrossWeightMeasure" },
        { "CII-SR-053", CiiContext.Products, "ram:ProductGroupID" },
        { "CII-SR-054", CiiContext.Products, "ram:EndItemTypeCode" },
        { "CII-SR-055", CiiContext.Products, "ram:EndItemName" },
        { "CII-SR-056", CiiContext.Products, "ram:AreaDensityMeasure" },
        { "CII-SR-057", CiiContext.Products, "ram:UseDescription" },
        { "CII-SR-058", CiiContext.Products, "ram:BrandName" },
        { "CII-SR-059", CiiContext.Products, "ram:SubBrandName" },
        { "CII-SR-060", CiiContext.Products, "ram:DrainedNetWeightMeasure" },
        { "CII-SR-061", CiiContext.Products, "ram:VariableMeasureIndicator" },
        { "CII-SR-062", CiiContext.Products, "ram:ColourCode" },
        { "CII-SR-063", CiiContext.Products, "ram:ColourDescription" },
        { "CII-SR-064", CiiContext.Products, "ram:Designation" },
        { "CII-SR-065", CiiContext.Products, "ram:FormattedCancellationAnnouncedLaunchDateTime" },
        { "CII-SR-066", CiiContext.Products, "ram:FormattedLatestProductDataChangeDateTime" },
        { "CII-SR-067", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ID" },
        { "CII-SR-068", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:TypeCode" },
        { "CII-SR-070", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ValueMeasure" },
        { "CII-SR-071", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:MeasurementMethodCode" },
        { "CII-SR-073", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ValueCode" },
        { "CII-SR-074", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ValueDateTime" },
        { "CII-SR-075", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ValueIndicator" },
        { "CII-SR-076", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ContentTypeCode" },
        { "CII-SR-077", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ValueSpecifiedBinaryFile" },
        { "CII-SR-078", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ApplicableProductCharacteristicCondition" },
        { "CII-SR-079", CiiContext.Products, "ram:ApplicableProductCharacteristic/ram:ApplicableReferencedStandard" },
        { "CII-SR-080", CiiContext.Products, "ram:ApplicableMaterialGoodsCharacteristic" },
        { "CII-SR-081", CiiContext.Products, "ram:DesignatedProductClassification/ram:SystemID" },
        { "CII-SR-082", CiiContext.Products, "ram:DesignatedProductClassification/ram:SystemName" },
        { "CII-SR-083", CiiContext.Products, "ram:DesignatedProductClassification/ram:ClassName" },
        { "CII-SR-084", CiiContext.Products, "ram:DesignatedProductClassification/ram:SubClassCode" },
        { "CII-SR-085", CiiContext.Products, "ram:DesignatedProductClassification/ram:ClassProductCharacteristic" },
        { "CII-SR-086", CiiContext.Products, "ram:DesignatedProductClassification/ram:ApplicableReferencedStandard" },
        { "CII-SR-087", CiiContext.Products, "ram:IndividualTradeProductInstance" },
        { "CII-SR-088", CiiContext.Products, "ram:CertificationEvidenceReferenceReferencedDocument" },
        { "CII-SR-089", CiiContext.Products, "ram:InspectionReferenceReferencedDocument" },
        { "CII-SR-091", CiiContext.Products, "ram:OriginTradeCountry/ram:Name" },
        { "CII-SR-092", CiiContext.Products, "ram:OriginTradeCountry/ram:SubordinateTradeCountrySubDivision" },
        { "CII-SR-093", CiiContext.Products, "ram:LinearSpatialDimension" },
        { "CII-SR-094", CiiContext.Products, "ram:MinimumLinearSpatialDimension" },
        { "CII-SR-095", CiiContext.Products, "ram:MaximumLinearSpatialDimension" },
        { "CII-SR-096", CiiContext.Products, "ram:ManufacturerTradeParty" },
        { "CII-SR-097", CiiContext.Products, "ram:PresentationSpecifiedBinaryFile" },
        { "CII-SR-098", CiiContext.Products, "ram:MSDSReferenceReferencedDocument" },
        { "CII-SR-099", CiiContext.Products, "ram:AdditionalReferenceReferencedDocument" },
        { "CII-SR-100", CiiContext.Products, "ram:LegalRightsOwnerTradeParty" },
        { "CII-SR-101", CiiContext.Products, "ram:BrandOwnerTradeParty" },
        { "CII-SR-102", CiiContext.Products, "ram:IncludedReferencedProduct" },
        { "CII-SR-103", CiiContext.Products, "ram:InformationNote" },
        { "CII-SR-104", CiiContext.LineAgreements, "ram:BuyerReference" },
        { "CII-SR-105", CiiContext.LineAgreements, "ram:BuyerRequisitionerTradeParty" },
        { "CII-SR-106", CiiContext.LineAgreements, "ram:ApplicableTradeDeliveryTerms" },
        { "CII-SR-107", CiiContext.LineAgreements, "ram:SellerOrderReferencedDocument" },
        { "CII-SR-108", CiiContext.LineAgreements, "ram:BuyerOrderReferencedDocument/ram:IssuerAssignedID" },
        { "CII-SR-109", CiiContext.LineAgreements, "ram:QuotationReferencedDocument" },
        { "CII-SR-110", CiiContext.LineAgreements, "ram:ContractReferencedDocument" },
        { "CII-SR-111", CiiContext.LineAgreements, "ram:DemandForecastReferencedDocument" },
        { "CII-SR-112", CiiContext.LineAgreements, "ram:PromotionalDealReferencedDocument" },
        { "CII-SR-113", CiiContext.LineAgreements, "ram:AdditionalReferencedDocument" },
        { "CII-SR-114", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:TypeCode" },
        { "CII-SR-115", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:MinimumQuantity" },
        { "CII-SR-116", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:MaximumQuantity" },
        { "CII-SR-117", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:ChangeReason" },
        { "CII-SR-118", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:OrderUnitConversionFactorNumeric" },
        { "CII-SR-120", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:ID" },
        { "CII-SR-121", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:SequenceNumeric" },
        { "CII-SR-122", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:CalculationPercent" },
        { "CII-SR-123", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:BasisAmount" },
        { "CII-SR-124", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:BasisQuantity" },
        { "CII-SR-125", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:PrepaidIndicator" },
        { "CII-SR-126", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:UnitBasisAmount" },
        { "CII-SR-127", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:ReasonCode" },
        { "CII-SR-128", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:Reason" },
        { "CII-SR-129", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:TypeCode" },
        { "CII-SR-130", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:CategoryTradeTax" },
        { "CII-SR-131", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AppliedTradeAllowanceCharge/ram:ActualTradeCurrencyExchange" },
        { "CII-SR-132", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:ValiditySpecifiedPeriod" },
        { "CII-SR-133", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:DeliveryTradeLocation" },
        { "CII-SR-134", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:TradeComparisonReferencePrice" },
        { "CII-SR-135", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:AssociatedReferencedDocument" },
        { "CII-SR-136", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:TypeCode" },
        { "CII-SR-138", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:MinimumQuantity" },
        { "CII-SR-139", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:MaximumQuantity" },
        { "CII-SR-140", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:ChangeReason" },
        { "CII-SR-141", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:OrderUnitConversionFactorNumeric" },
        { "CII-SR-142", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:AppliedTradeAllowanceCharge" },
        { "CII-SR-143", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:ValiditySpecifiedPeriod" },
        { "CII-SR-144", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:DeliveryTradeLocation" },
        { "CII-SR-145", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:TradeComparisonReferencePrice" },
        { "CII-SR-146", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:AssociatedReferencedDocument" },
        { "CII-SR-147", CiiContext.LineAgreements, "ram:RequisitionerReferencedDocument" },
        { "CII-SR-148", CiiContext.LineAgreements, "ram:ItemSellerTradeParty" },
        { "CII-SR-149", CiiContext.LineAgreements, "ram:ItemBuyerTradeParty" },
        { "CII-SR-150", CiiContext.LineAgreements, "ram:IncludedSpecifiedMarketplace" },
        { "CII-SR-151", CiiContext.LineDeliveries, "ram:RequestedQuantity" },
        { "CII-SR-152", CiiContext.LineDeliveries, "ram:ReceivedQuantity" },
        { "CII-SR-153", CiiContext.LineDeliveries, "ram:ChargeFreeQuantity" },
        { "CII-SR-154", CiiContext.LineDeliveries, "ram:PackageQuantity" },
        { "CII-SR-155", CiiContext.LineDeliveries, "ram:ProductUnitQuantity" },
        { "CII-SR-156", CiiContext.LineDeliveries, "ram:PerPackageUnitQuantity" },
        { "CII-SR-157", CiiContext.LineDeliveries, "ram:NetWeightMeasure" },
        { "CII-SR-158", CiiContext.LineDeliveries, "ram:GrossWeightMeasure" },
        { "CII-SR-159", CiiContext.LineDeliveries, "ram:TheoreticalWeightMeasure" },
        { "CII-SR-160", CiiContext.LineDeliveries, "ram:DespatchedQuantity" },
        { "CII-SR-161", CiiContext.LineDeliveries, "ram:SpecifiedDeliveryAdjustment" },
        { "CII-SR-162", CiiContext.LineDeliveries, "ram:IncludedSupplyChainPackaging" },
        { "CII-SR-163", CiiContext.LineDeliveries, "ram:RelatedSupplyChainConsignment" },
        { "CII-SR-164", CiiContext.LineDeliveries, "ram:ShipToTradeParty" },
        { "CII-SR-165", CiiContext.LineDeliveries, "ram:UltimateShipToTradeParty" },
        { "CII-SR-166", CiiContext.LineDeliveries, "ram:ShipFromTradeParty" },
        { "CII-SR-167", CiiContext.LineDeliveries, "ram:ActualDespatchSupplyChainEvent" },
        { "CII-SR-168", CiiContext.LineDeliveries, "ram:ActualPickUpSupplyChainEvent" },
        { "CII-SR-169", CiiContext.LineDeliveries, "ram:RequestedDeliverySupplyChainEvent" },
        { "CII-SR-170", CiiContext.LineDeliveries, "ram:ActualDeliverySupplyChainEvent" },
        { "CII-SR-171", CiiContext.LineDeliveries, "ram:ActualReceiptSupplyChainEvent" },
        { "CII-SR-172", CiiContext.LineDeliveries, "ram:AdditionalReferencedDocument" },
        { "CII-SR-173", CiiContext.LineDeliveries, "ram:DespatchAdviceReferencedDocument" },
        { "CII-SR-174", CiiContext.LineDeliveries, "ram:ReceivingAdviceReferencedDocument" },
        { "CII-SR-175", CiiContext.LineDeliveries, "ram:DeliveryNoteReferencedDocument" },
        { "CII-SR-176", CiiContext.LineDeliveries, "ram:ConsumptionReportReferencedDocument" },
        { "CII-SR-177", CiiContext.LineDeliveries, "ram:PackingListReferencedDocument" },
        { "CII-SR-178", CiiContext.LineSettlements, "ram:PaymentReference" },
        { "CII-SR-179", CiiContext.LineSettlements, "ram:InvoiceIssuerReference" },
        { "CII-SR-180", CiiContext.LineSettlements, "ram:TotalAdjustmentAmount" },
        { "CII-SR-181", CiiContext.LineSettlements, "ram:DiscountIndicator" },
        { "CII-SR-182", CiiContext.LineSettlements, "ram:ApplicableTradeTax/ram:CalculatedAmount" },
        { "CII-SR-183", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ChargeIndicator/udt:IndicatorString" },
        { "CII-SR-184", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ID" },
        { "CII-SR-185", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:SequenceNumeric" },
        { "CII-SR-186", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:CalculationPercent@format" },
        { "CII-SR-187", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:BasisQuantity" },
        { "CII-SR-188", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:PrepaidIndicator" },
        { "CII-SR-189", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:UnitBasisAmount" },
        { "CII-SR-190", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:TypeCode" },
        { "CII-SR-191", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:CategoryTradeTax" },
        { "CII-SR-192", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ActualTradeCurrencyExchange" },
        { "CII-SR-193", CiiContext.LineSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ID" },
        { "CII-SR-194", CiiContext.LineSettlements, "ram:SubtotalCalculatedTradeTax" },
        { "CII-SR-195", CiiContext.LineSettlements, "ram:SpecifiedLogisticsServiceCharge" },
        { "CII-SR-196", CiiContext.LineSettlements, "ram:SpecifiedTradePaymentTerms" },
        { "CII-SR-197", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:ChargeTotalAmount" },
        { "CII-SR-198", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:AllowanceTotalAmount" },
        { "CII-SR-199", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:TaxBasisTotalAmount" },
        { "CII-SR-200", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:TaxTotalAmount" },
        { "CII-SR-201", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:GrandTotalAmount" },
        { "CII-SR-202", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:InformationAmount" },
        { "CII-SR-203", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:TotalAllowanceChargeAmount" },
        { "CII-SR-204", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:TotalRetailValueInformationAmount" },
        { "CII-SR-205", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:GrossLineTotalAmount" },
        { "CII-SR-206", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:NetLineTotalAmount" },
        { "CII-SR-207", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:NetIncludingTaxesLineTotalAmount" },
        { "CII-SR-208", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementLineMonetarySummation/ram:ProductWeightLossInformationAmount" },
        { "CII-SR-209", CiiContext.LineSettlements, "ram:SpecifiedFinancialAdjustment" },
        { "CII-SR-210", CiiContext.LineSettlements, "ram:InvoiceReferencedDocument" },
        { "CII-SR-212", CiiContext.LineSettlements, "ram:PayableSpecifiedTradeAccountingAccount" },
        { "CII-SR-213", CiiContext.LineSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:SetTriggerCode" },
        { "CII-SR-214", CiiContext.LineSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:TypeCode" },
        { "CII-SR-215", CiiContext.LineSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:AmountTypeCode" },
        { "CII-SR-216", CiiContext.LineSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:Name" },
        { "CII-SR-217", CiiContext.LineSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:CostReferenceDimensionPattern" },
        { "CII-SR-218", CiiContext.LineSettlements, "ram:PurchaseSpecifiedTradeAccountingAccount" },
        { "CII-SR-219", CiiContext.LineSettlements, "ram:SalesSpecifiedTradeAccountingAccount" },
        { "CII-SR-220", CiiContext.LineSettlements, "ram:SpecifiedTradeSettlementFinancialCard" },
        { "CII-SR-221", CiiContext.LineDocuments, "ram:IncludedSubordinateTradeLineItem" },
        { "CII-SR-222", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:RoleCode" },
        { "CII-SR-223", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:SpecifiedLegalOrganization/ram:LegalClassificationCode" },
        { "CII-SR-224", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:SpecifiedLegalOrganization/ram:Name" },
        { "CII-SR-225", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:SpecifiedLegalOrganization/ram:PostalTradeAddress" },
        { "CII-SR-226", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:SpecifiedLegalOrganization/ram:AuthorizedLegalRegistration" },
        { "CII-SR-227", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:ID" },
        { "CII-SR-228", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:TypeCode" },
        { "CII-SR-229", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:JobTitle" },
        { "CII-SR-230", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:Responsibility" },
        { "CII-SR-231", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:PersonID" },
        { "CII-SR-232", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:TelephoneUniversalCommunication/ram:URIID" },
        { "CII-SR-233", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:TelephoneUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-234", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:DirectTelephoneUniversalCommunication" },
        { "CII-SR-235", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:MobileTelephoneUniversalCommunication" },
        { "CII-SR-236", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:FaxUniversalCommunication" },
        { "CII-SR-237", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:EmailURIUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-238", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:EmailURIUniversalCommunication/ram:CompleteNumber" },
        { "CII-SR-239", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:TelexUniversalCommunication" },
        { "CII-SR-240", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:VOIPUniversalCommunication" },
        { "CII-SR-241", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:InstantMessagingUniversalCommunication" },
        { "CII-SR-242", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:SpecifiedNote" },
        { "CII-SR-243", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact/ram:SpecifiedContactPerson" },
        { "CII-SR-244", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:URIUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-245", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:URIUniversalCommunication/ram:CompleteNumber" },
        { "CII-SR-246", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:SpecifiedTaxRegistration/ram:AssociatedRegisteredTax" },
        { "CII-SR-247", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:EndPointURIUniversalCommunication" },
        { "CII-SR-248", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:LogoAssociatedSpecifiedBinaryFile" },
        { "CII-SR-249", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:RoleCode" },
        { "CII-SR-250", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:Description" },
        { "CII-SR-251", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:SpecifiedLegalOrganization/ram:LegalClassificationCode" },
        { "CII-SR-252", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:SpecifiedLegalOrganization/ram:Name" },
        { "CII-SR-254", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:SpecifiedLegalOrganization/ram:PostalTradeAddress" },
        { "CII-SR-255", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:SpecifiedLegalOrganization/ram:AuthorizedLegalRegistration" },
        { "CII-SR-256", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:ID" },
        { "CII-SR-257", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:TypeCode" },
        { "CII-SR-258", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:JobTitle" },
        { "CII-SR-259", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:Responsibility" },
        { "CII-SR-260", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:PersonID" },
        { "CII-SR-261", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:TelephoneUniversalCommunication/ram:URIID" },
        { "CII-SR-262", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:TelephoneUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-263", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:DirectTelephoneUniversalCommunication" },
        { "CII-SR-264", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:MobileTelephoneUniversalCommunication" },
        { "CII-SR-265", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:FaxUniversalCommunication" },
        { "CII-SR-266", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:EmailURIUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-267", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:EmailURIUniversalCommunication/ram:CompleteNumber" },
        { "CII-SR-268", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:TelexUniversalCommunication" },
        { "CII-SR-269", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:VOIPUniversalCommunication" },
        { "CII-SR-270", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:InstantMessagingUniversalCommunication" },
        { "CII-SR-271", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:SpecifiedNote" },
        { "CII-SR-272", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact/ram:SpecifiedContactPerson" },
        { "CII-SR-273", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:URIUniversalCommunication/ram:ChannelCode" },
        { "CII-SR-274", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:URIUniversalCommunication/ram:CompleteNumber" },
        { "CII-SR-275", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:SpecifiedTaxRegistration/ram:AssociatedRegisteredTax" },
        { "CII-SR-276", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:EndPointURIUniversalCommunication" },
        { "CII-SR-277", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:LogoAssociatedSpecifiedBinaryFile" },
        { "CII-SR-278", CiiContext.HeaderAgreements, "ram:SalesAgentTradeParty" },
        { "CII-SR-279", CiiContext.HeaderAgreements, "ram:BuyerRequisitionerTradeParty" },
        { "CII-SR-280", CiiContext.HeaderAgreements, "ram:BuyerAssignedAccountantTradeParty" },
        { "CII-SR-281", CiiContext.HeaderAgreements, "ram:SellerAssignedAccountantTradeParty" },
        { "CII-SR-282", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:ID" },
        { "CII-SR-283", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:GlobalID" },
        { "CII-SR-284", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:RoleCode" },
        { "CII-SR-285", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:Description" },
        { "CII-SR-286", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:SpecifiedLegalOrganization" },
        { "CII-SR-287", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:DefinedTradeContact" },
        { "CII-SR-288", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:URIUniversalCommunication" },
        { "CII-SR-289", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:SpecifiedTaxRegistration/ram:AssociatedRegisteredTax" },
        { "CII-SR-290", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:EndPointURIUniversalCommunication" },
        { "CII-SR-291", CiiContext.HeaderAgreements, "ram:SellerTaxRepresentativeTradeParty/ram:LogoAssociatedSpecifiedBinaryFile" },
        { "CII-SR-292", CiiContext.HeaderAgreements, "ram:ProductEndUserTradeParty" },
        { "CII-SR-293", CiiContext.HeaderAgreements, "ram:ApplicableTradeDeliveryTerms" },
        { "CII-SR-294", CiiContext.HeaderAgreements, "ram:SellerOrderReferencedDocument/ram:LineID" },
        { "CII-SR-295", CiiContext.HeaderAgreements, "ram:BuyerOrderReferencedDocument/ram:LineID" },
        { "CII-SR-296", CiiContext.HeaderAgreements, "ram:QuotationReferencedDocument" },
        { "CII-SR-297", CiiContext.HeaderAgreements, "ram:OrderResponseReferencedDocument" },
        { "CII-SR-298", CiiContext.HeaderAgreements, "ram:ContractReferencedDocument/ram:LineID" },
        { "CII-SR-299", CiiContext.HeaderAgreements, "ram:DemandForecastReferencedDocument" },
        { "CII-SR-300", CiiContext.HeaderAgreements, "ram:SupplyInstructionReferencedDocument" },
        { "CII-SR-301", CiiContext.HeaderAgreements, "ram:PromotionalDealReferencedDocument" },
        { "CII-SR-302", CiiContext.HeaderAgreements, "ram:PriceListReferencedDocument" },
        { "CII-SR-303", CiiContext.HeaderAgreements, "ram:AdditionalReferencedDocument/ram:LineID" },
        { "CII-SR-304", CiiContext.HeaderAgreements, "ram:RequisitionerReferencedDocument" },
        { "CII-SR-305", CiiContext.HeaderAgreements, "ram:BuyerAgentTradeParty" },
        { "CII-SR-306", CiiContext.HeaderAgreements, "ram:PurchaseConditionsReferencedDocument" },
        { "CII-SR-307", CiiContext.HeaderAgreements, "ram:SpecifiedProcuringProject/ram:Description" },
        { "CII-SR-308", CiiContext.HeaderDeliveries, "ram:RelatedSupplyChainConsignment" },
        { "CII-SR-309", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:RoleCode" },
        { "CII-SR-310", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:Description" },
        { "CII-SR-311", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:SpecifiedLegalOrganization" },
        { "CII-SR-312", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:DefinedTradeContact" },
        { "CII-SR-313", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:URIUniversalCommunication" },
        { "CII-SR-314", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:SpecifiedTaxRegistration" },
        { "CII-SR-315", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:EndPointURIUniversalCommunication" },
        { "CII-SR-316", CiiContext.HeaderDeliveries, "ram:ShipToTradeParty/ram:LogoAssociatedSpecifiedBinaryFile" },
        { "CII-SR-317", CiiContext.HeaderDeliveries, "ram:UltimateShipToTradeParty" },
        { "CII-SR-318", CiiContext.HeaderDeliveries, "ram:ShipFromTradeParty" },
        { "CII-SR-319", CiiContext.HeaderDeliveries, "ram:ActualDespatchSupplyChainEvent" },
        { "CII-SR-320", CiiContext.HeaderDeliveries, "ram:ActualPickUpSupplyChainEvent" },
        { "CII-SR-321", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:ID" },
        { "CII-SR-322", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:OccurrenceDateTime/udt:DateTime" },
        { "CII-SR-323", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:TypeCode" },
        { "CII-SR-324", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:Description" },
        { "CII-SR-325", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:DescriptionBinaryObject" },
        { "CII-SR-326", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:UnitQuantity" },
        { "CII-SR-327", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:LatestOccurrenceDateTime" },
        { "CII-SR-328", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:EarliestOccurrenceDateTime" },
        { "CII-SR-329", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:OccurrenceSpecifiedPeriod" },
        { "CII-SR-330", CiiContext.HeaderDeliveries, "ram:ActualDeliverySupplyChainEvent/ram:OccurrenceLogisticsLocation" },
        { "CII-SR-331", CiiContext.HeaderDeliveries, "ram:ActualReceiptSupplyChainEvent" },
        { "CII-SR-332", CiiContext.HeaderDeliveries, "ram:AdditionalReferencedDocument" },
        { "CII-SR-333", CiiContext.HeaderDeliveries, "ram:DespatchAdviceReferencedDocument/ram:LineID" },
        { "CII-SR-334", CiiContext.HeaderDeliveries, "ram:DespatchAdviceReferencedDocument/ram:LineID" },
        { "CII-SR-335", CiiContext.HeaderDeliveries, "ram:DeliveryNoteReferencedDocument" },
        { "CII-SR-336", CiiContext.HeaderDeliveries, "ram:ConsumptionReportReferencedDocument" },
        { "CII-SR-337", CiiContext.HeaderDeliveries, "ram:PreviousDeliverySupplyChainEvent" },
        { "CII-SR-338", CiiContext.HeaderDeliveries, "ram:PackingListReferencedDocument" },
        { "CII-SR-339", CiiContext.HeaderSettlements, "ram:DuePayableAmount" },
        { "CII-SR-340", CiiContext.HeaderSettlements, "ram:CreditorReferenceTypeCode" },
        { "CII-SR-341", CiiContext.HeaderSettlements, "ram:CreditorReferenceType" },
        { "CII-SR-342", CiiContext.HeaderSettlements, "ram:CreditorReferenceIssuerID" },
        { "CII-SR-344", CiiContext.HeaderSettlements, "ram:PaymentCurrencyCode" },
        { "CII-SR-345", CiiContext.HeaderSettlements, "ram:InvoiceIssuerReference" },
        { "CII-SR-346", CiiContext.HeaderSettlements, "ram:InvoiceDateTime" },
        { "CII-SR-347", CiiContext.HeaderSettlements, "ram:NextInvoiceDateTime" },
        { "CII-SR-348", CiiContext.HeaderSettlements, "ram:CreditReasonCode" },
        { "CII-SR-349", CiiContext.HeaderSettlements, "ram:CreditReason" },
        { "CII-SR-350", CiiContext.HeaderSettlements, "ram:InvoicerTradeParty" },
        { "CII-SR-351", CiiContext.HeaderSettlements, "ram:InvoiceeTradeParty" },
        { "CII-SR-352", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:RoleCode" },
        { "CII-SR-353", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:Description" },
        { "CII-SR-354", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:LegalClassificationCode" },
        { "CII-SR-355", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:Name" },
        { "CII-SR-356", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:TradingBusinessName" },
        { "CII-SR-357", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:PostalTradeAddress" },
        { "CII-SR-358", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedLegalOrganization/ram:AuthorizedLegalRegistration" },
        { "CII-SR-359", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:DefinedTradeContact" },
        { "CII-SR-360", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:PostalTradeAddress" },
        { "CII-SR-361", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:URIUniversalCommunication" },
        { "CII-SR-362", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:SpecifiedTaxRegistration" },
        { "CII-SR-363", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:EndPointURIUniversalCommunication" },
        { "CII-SR-364", CiiContext.HeaderSettlements, "ram:PayeeTradeParty/ram:LogoAssociatedSpecifiedBinaryFile" },
        { "CII-SR-365", CiiContext.HeaderSettlements, "ram:PayerTradeParty" },
        { "CII-SR-366", CiiContext.HeaderSettlements, "ram:TaxApplicableTradeCurrencyExchange" },
        { "CII-SR-367", CiiContext.HeaderSettlements, "ram:InvoiceApplicableTradeCurrencyExchange" },
        { "CII-SR-368", CiiContext.HeaderSettlements, "ram:PaymentApplicableTradeCurrencyExchange" },
        { "CII-SR-369", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PaymentChannelCode" },
        { "CII-SR-370", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:GuaranteeMethodCode" },
        { "CII-SR-371", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PaymentMethodCode" },
        { "CII-SR-372", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:MicrochipIndicator" },
        { "CII-SR-373", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:TypeCode" },
        { "CII-SR-375", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:ExpiryDate" },
        { "CII-SR-376", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:VerificationNumeric" },
        { "CII-SR-377", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:ValidFromDateTime" },
        { "CII-SR-378", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:CreditLimitAmount" },
        { "CII-SR-379", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:CreditAvailableAmount" },
        { "CII-SR-380", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:InterestRatePercent" },
        { "CII-SR-381", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ApplicableTradeSettlementFinancialCard/ram:Description" },
        { "CII-SR-382", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PayerPartyDebtorFinancialAccount/ram:AccountName" },
        { "CII-SR-384", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PayerSpecifiedDebtorFinancialInstitution/ram:ClearingSystemName" },
        { "CII-SR-385", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PayerSpecifiedDebtorFinancialInstitution/ram:Name" },
        { "CII-SR-386", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PayerSpecifiedDebtorFinancialInstitution/ram:LocationFinancialInstitutionAddress" },
        { "CII-SR-388", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ID" },
        { "CII-SR-389", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:SequenceNumeric" },
        { "CII-SR-390", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:BasisQuantity" },
        { "CII-SR-391", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:PrepaidIndicator" },
        { "CII-SR-392", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:UnitBasisAmount" },
        { "CII-SR-393", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:TypeCode" },
        { "CII-SR-394", CiiContext.HeaderSettlements, "ram:SpecifiedTradeAllowanceCharge/ram:ActualTradeCurrencyExchange" },
        { "CII-SR-395", CiiContext.HeaderSettlements, "ram:SubtotalCalculatedTradeTax" },
        { "CII-SR-396", CiiContext.HeaderSettlements, "ram:SpecifiedLogisticsServiceCharge" },
        { "CII-SR-397", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:ID" },
        { "CII-SR-398", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:FromEventCode" },
        { "CII-SR-399", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:SettlementPeriodMeasure" },
        { "CII-SR-400", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:DueDateDateTime/udt:DateTime" },
        { "CII-SR-401", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:TypeCode" },
        { "CII-SR-402", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:InstructionTypeCode" },
        { "CII-SR-404", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:PartialPaymentPercent" },
        { "CII-SR-405", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:PaymentMeansID" },
        { "CII-SR-406", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:PartialPaymentAmount" },
        { "CII-SR-407", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:ApplicableTradePaymentPenaltyTerms" },
        { "CII-SR-408", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:ApplicableTradePaymentDiscountTerms" },
        { "CII-SR-409", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:PayeeTradeParty" },
        { "CII-SR-411", CiiContext.HeaderSummations, "ram:InformationAmount" },
        { "CII-SR-412", CiiContext.HeaderSummations, "ram:TotalDiscountAmount" },
        { "CII-SR-413", CiiContext.HeaderSummations, "ram:TotalAllowanceChargeAmount" },
        { "CII-SR-414", CiiContext.HeaderSummations, "ram:RetailValueExcludingTaxInformationAmount" },
        { "CII-SR-415", CiiContext.HeaderSummations, "ram:TotalDepositFeeInformationAmount" },
        { "CII-SR-416", CiiContext.HeaderSummations, "ram:ProductValueExcludingTobaccoTaxInformationAmount" },
        { "CII-SR-417", CiiContext.HeaderSummations, "ram:TotalRetailValueInformationAmount" },
        { "CII-SR-418", CiiContext.HeaderSummations, "ram:GrossLineTotalAmount" },
        { "CII-SR-419", CiiContext.HeaderSummations, "ram:NetLineTotalAmount" },
        { "CII-SR-420", CiiContext.HeaderSummations, "ram:NetIncludingTaxesLineTotalAmount" },
        { "CII-SR-421", CiiContext.HeaderSettlements, "ram:SpecifiedFinancialAdjustment" },
        { "CII-SR-422", CiiContext.HeaderSettlements, "ram:InvoiceReferencedDocument/ram:LineID" },
        { "CII-SR-423", CiiContext.HeaderSettlements, "ram:ProFormaInvoiceReferencedDocument" },
        { "CII-SR-424", CiiContext.HeaderSettlements, "ram:LetterOfCreditReferencedDocument" },
        { "CII-SR-425", CiiContext.HeaderSettlements, "ram:FactoringAgreementReferencedDocument" },
        { "CII-SR-426", CiiContext.HeaderSettlements, "ram:FactoringListReferencedDocument" },
        { "CII-SR-427", CiiContext.HeaderSettlements, "ram:PayableSpecifiedTradeAccountingAccount" },
        { "CII-SR-428", CiiContext.HeaderSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:SetTriggerCode" },
        { "CII-SR-429", CiiContext.HeaderSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:TypeCode" },
        { "CII-SR-430", CiiContext.HeaderSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:AmountTypeCode" },
        { "CII-SR-431", CiiContext.HeaderSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:Name" },
        { "CII-SR-432", CiiContext.HeaderSettlements, "ram:ReceivableSpecifiedTradeAccountingAccount/ram:CostReferenceDimensionPattern" },
        { "CII-SR-433", CiiContext.HeaderSettlements, "ram:PurchaseSpecifiedTradeAccountingAccount" },
        { "CII-SR-434", CiiContext.HeaderSettlements, "ram:SalesSpecifiedTradeAccountingAccount" },
        { "CII-SR-435", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementFinancialCard" },
        { "CII-SR-436", CiiContext.HeaderSettlements, "ram:SpecifiedAdvancePayment" },
        { "CII-SR-437", CiiContext.HeaderSettlements, "ram:UltimatePayeeTradeParty" },
        { "CII-SR-438", CiiContext.Root, "ram:ValuationBreakdownStatement" },
        { "CII-SR-442", CiiContext.HeaderAgreements, "ram:Reference" },
        { "CII-SR-443", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:ID" },
        { "CII-SR-444", CiiContext.HeaderSettlements, "ram:SpecifiedTradeSettlementPaymentMeans/ram:PayerPartyDebtorFinancialAccount/ram:ProprietaryID" },
        { "CII-SR-445", CiiContext.LineAgreements, "ram:GrossPriceProductTradePrice/ram:IncludedTradeTax" },
        { "CII-SR-446", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:IncludedTradeTax" },
        { "CII-SR-447", CiiContext.LineAgreements, "ram:UltimateCustomerOrderReferencedDocument" },
        { "CII-SR-448", CiiContext.HeaderAgreements, "ram:UltimateCustomerOrderReferencedDocument" },
        { "CII-SR-464", CiiContext.PaymentMeans, "ram:PayerSpecifiedDebtorFinancialInstitution" },
        { "CII-DT-001", CiiContext.NamedIdentifiers, "@schemeName" },
        { "CII-DT-002", CiiContext.NamedIdentifiers, "@schemeAgencyName" },
        { "CII-DT-003", CiiContext.NamedIdentifiers, "@schemeDataURI" },
        { "CII-DT-004", CiiContext.NamedIdentifiers, "@schemeURI" },
        { "CII-DT-005", CiiContext.NamedIdentifiers, "@schemeID" },
        { "CII-DT-006", CiiContext.NamedIdentifiers, "@schemeAgencyID" },
        { "CII-DT-007", CiiContext.NamedIdentifiers, "@schemeVersionID" },
        { "CII-DT-008", CiiContext.TypeCodes, "@name" },
        { "CII-DT-009", CiiContext.TypeCodes, "@listURI" },
        { "CII-DT-013", CiiContext.Root, "@languageID" },
        { "CII-DT-014", CiiContext.Root, "@languageLocaleID" },
        { "CII-DT-016", CiiContext.ReferencedDocuments, "ram:StatusCode" },
        { "CII-DT-017", CiiContext.ReferencedDocuments, "ram:CopyIndicator" },
        { "CII-DT-019", CiiContext.ReferencedDocuments, "ram:GlobalID" },
        { "CII-DT-020", CiiContext.ReferencedDocuments, "ram:RevisionID" },
        { "CII-DT-023", CiiContext.ReferencedDocuments, "ram:Information" },
        { "CII-DT-025", CiiContext.ReferencedDocuments, "ram:SectionName" },
        { "CII-DT-026", CiiContext.ReferencedDocuments, "ram:PreviousRevisionID" },
        { "CII-DT-028", CiiContext.ReferencedDocuments, "ram:EffectiveSpecifiedPeriod" },
        { "CII-DT-029", CiiContext.ReferencedDocuments, "ram:IssuerTradeParty" },
        { "CII-DT-030", CiiContext.ReferencedDocuments, "ram:AttachedSpecifiedBinaryFile" },
        { "CII-DT-031", CiiContext.Amounts, "@currencyID" },
        { "CII-DT-032", CiiContext.Amounts, "@currencyCodeListVersionID" },
        { "CII-DT-034", CiiContext.Quantities, "@unitCodeListID" },
        { "CII-DT-035", CiiContext.Quantities, "@unitCodeListAgencyID" },
        { "CII-DT-036", CiiContext.Quantities, "@unitCodeListAgencyName" },
        { "CII-DT-038", CiiContext.TradeTaxes, "ram:CalculatedRate" },
        { "CII-DT-039", CiiContext.TradeTaxes, "ram:CalculationSequenceNumeric" },
        { "CII-DT-040", CiiContext.TradeTaxes, "ram:BasisQuantity" },
        { "CII-DT-042", CiiContext.TradeTaxes, "ram:UnitBasisAmount" },
        { "CII-DT-043", CiiContext.TradeTaxes, "ram:LineTotalBasisAmount" },
        { "CII-DT-044", CiiContext.TradeTaxes, "ram:AllowanceChargeBasisAmount" },
        { "CII-DT-045", CiiContext.LineTaxCategoryCodes, "@listID" },
        { "CII-DT-046", CiiContext.LineTaxCategoryCodes, "@listAgencyID" },
        { "CII-DT-047", CiiContext.LineTaxCategoryCodes, "@listVersionID" },
        { "CII-DT-048", CiiContext.LineTaxCategoryCodes, "@listURI" },
        { "CII-DT-049", CiiContext.TradeTaxes, "ram:CurrencyCode" },
        { "CII-DT-050", CiiContext.TradeTaxes, "ram:Jurisdiction" },
        { "CII-DT-051", CiiContext.TradeTaxes, "ram:CustomsDutyIndicator" },
        { "CII-DT-053", CiiContext.TradeTaxes, "ram:TaxBasisAllowanceRate" },
        { "CII-DT-055", CiiContext.TradeTaxes, "ram:Type" },
        { "CII-DT-056", CiiContext.TradeTaxes, "ram:InformationAmount" },
        { "CII-DT-057", CiiContext.TradeTaxes, "ram:CategoryName" },
        { "CII-DT-059", CiiContext.TradeTaxes, "ram:RateApplicablePercent@format" },
        { "CII-DT-060", CiiContext.TradeTaxes, "ram:SpecifiedTradeAccountingAccount" },
        { "CII-DT-061", CiiContext.TradeTaxes, "ram:ServiceSupplyTradeCountry" },
        { "CII-DT-062", CiiContext.TradeTaxes, "ram:BuyerRepayableTaxSpecifiedTradeAccountingAccount" },
        { "CII-DT-063", CiiContext.TradeTaxes, "ram:SellerPayableTaxSpecifiedTradeAccountingAccount" },
        { "CII-DT-064", CiiContext.TradeTaxes, "ram:SellerRefundableTaxSpecifiedTradeAccountingAccount" },
        { "CII-DT-065", CiiContext.TradeTaxes, "ram:BuyerDeductibleTaxSpecifiedTradeAccountingAccount" },
        { "CII-DT-066", CiiContext.TradeTaxes, "ram:BuyerNonDeductibleTaxSpecifiedTradeAccountingAccount" },
        { "CII-DT-067", CiiContext.TradeTaxes, "ram:PlaceApplicableTradeLocation" },
        { "CII-DT-068", CiiContext.BillingPeriods, "ram:StartDateTime/udt:DateTime" },
        { "CII-DT-069", CiiContext.BillingPeriods, "ram:DurationMeasure" },
        { "CII-DT-070", CiiContext.BillingPeriods, "ram:InclusiveIndicator" },
        { "CII-DT-071", CiiContext.BillingPeriods, "ram:Description" },
        { "CII-DT-072", CiiContext.BillingPeriods, "ram:EndDateTime/udt:DateTime" },
        { "CII-DT-073", CiiContext.BillingPeriods, "ram:CompleteDateTime" },
        { "CII-DT-074", CiiContext.BillingPeriods, "ram:OpenIndicator" },
        { "CII-DT-075", CiiContext.BillingPeriods, "ram:SeasonCode" },
        { "CII-DT-076", CiiContext.BillingPeriods, "ram:ID" },
        { "CII-DT-077", CiiContext.BillingPeriods, "ram:Name" },
        { "CII-DT-078", CiiContext.BillingPeriods, "ram:SequenceNumeric" },
        { "CII-DT-079", CiiContext.BillingPeriods, "ram:StartDateFlexibilityCode" },
        { "CII-DT-080", CiiContext.BillingPeriods, "ram:ContinuousIndicator" },
        { "CII-DT-081", CiiContext.BillingPeriods, "ram:PurposeCode" },
        { "CII-DT-082", CiiContext.PostalAddresses, "ram:ID" },
        { "CII-DT-083", CiiContext.PostalAddresses, "ram:PostOfficeBox" },
        { "CII-DT-084", CiiContext.PostalAddresses, "ram:BuildingName" },
        { "CII-DT-086", CiiContext.PostalAddresses, "ram:LineFour" },
        { "CII-DT-087", CiiContext.PostalAddresses, "ram:LineFive" },
        { "CII-DT-088", CiiContext.PostalAddresses, "ram:StreetName" },
        { "CII-DT-089", CiiContext.PostalAddresses, "ram:CitySubDivisionName" },
        { "CII-DT-090", CiiContext.PostalAddresses, "ram:CountryName" },
        { "CII-DT-091", CiiContext.PostalAddresses, "ram:CountrySubDivisionID" },
        { "CII-DT-092", CiiContext.PostalAddresses, "ram:AttentionOf" },
        { "CII-DT-093", CiiContext.PostalAddresses, "ram:CareOf" },
        { "CII-DT-094", CiiContext.PostalAddresses, "ram:BuildingNumber" },
        { "CII-DT-095", CiiContext.PostalAddresses, "ram:DepartmentName" },
        { "CII-DT-096", CiiContext.PostalAddresses, "ram:AdditionalStreetName" },
        { "CII-DT-101", CiiContext.Identifiers, "@schemeName" },
        { "CII-DT-102", CiiContext.Identifiers, "@schemeAgencyName" },
        { "CII-DT-103", CiiContext.Identifiers, "@schemeDataURI" },
        { "CII-DT-104", CiiContext.Identifiers, "@schemeURI" },
    };

    /// <summary>The rules of the same artefacts whose test is <c>count(path) &lt;= 1</c>.</summary>
    public static TheoryData<string, CiiContext, string> AtMostOncePaths { get; } = new()
    {
        { "CII-SR-003", CiiContext.DocumentContext, "ram:BusinessProcessSpecifiedDocumentContextParameter" },
        { "CII-SR-030", CiiContext.DocumentNotes, "ram:Content" },
        { "CII-SR-440", CiiContext.PriceAllowances, "ram:ActualAmount" },
        { "CII-SR-441", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:ChargeAmount" },
        { "CII-SR-452", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms" },
        { "CII-SR-453", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:Description" },
        { "CII-SR-455", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:DefinedTradeContact" },
        { "CII-SR-456", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:DefinedTradeContact" },
        { "CII-SR-459", CiiContext.HeaderAgreements, "ram:SellerTradeParty/ram:URIUniversalCommunication" },
        { "CII-SR-460", CiiContext.HeaderAgreements, "ram:BuyerTradeParty/ram:URIUniversalCommunication" },
        { "CII-SR-461", CiiContext.HeaderSettlements, "ram:ApplicableTradeTax/ram:TaxPointDate" },
        { "CII-SR-472", CiiContext.AllowanceCharges, "ram:CategoryTradeTax" },
        { "CII-SR-473", CiiContext.AllowanceCharges, "ram:ActualAmount" },
        { "CII-SR-477", CiiContext.HeaderSummations, "ram:LineTotalAmount" },
        { "CII-SR-478", CiiContext.HeaderSummations, "ram:ChargeTotalAmount" },
        { "CII-SR-479", CiiContext.HeaderSummations, "ram:AllowanceTotalAmount" },
        { "CII-SR-480", CiiContext.HeaderSummations, "ram:TaxBasisTotalAmount" },
        { "CII-SR-481", CiiContext.HeaderSummations, "ram:RoundingAmount" },
        { "CII-SR-482", CiiContext.HeaderSummations, "ram:GrandTotalAmount" },
        { "CII-SR-483", CiiContext.HeaderSummations, "ram:InformationAmount" },
        { "CII-SR-484", CiiContext.HeaderSummations, "ram:TotalPrepaidAmount" },
        { "CII-SR-485", CiiContext.HeaderSummations, "ram:TotalDiscountAmount" },
        { "CII-SR-486", CiiContext.HeaderSummations, "ram:TotalAllowanceChargeAmount" },
        { "CII-SR-487", CiiContext.HeaderSummations, "ram:DuePayableAmount" },
        { "CII-SR-488", CiiContext.HeaderSummations, "ram:RetailValueExcludingTaxInformationAmount" },
        { "CII-SR-489", CiiContext.HeaderSummations, "ram:TotalDepositFeeInformationAmount" },
        { "CII-SR-490", CiiContext.HeaderSummations, "ram:ProductValueExcludingTobaccoTaxInformationAmount" },
        { "CII-SR-491", CiiContext.HeaderSummations, "ram:TotalRetailValueInformationAmount" },
        { "CII-SR-492", CiiContext.HeaderSummations, "ram:GrossLineTotalAmount" },
        { "CII-SR-493", CiiContext.HeaderSummations, "ram:NetLineTotalAmount" },
        { "CII-SR-494", CiiContext.HeaderSummations, "ram:NetIncludingTaxesLineTotalAmount" },
        { "CII-SR-497", CiiContext.HeaderSettlements, "ram:SpecifiedTradePaymentTerms/ram:DirectDebitMandateID" },
    };

    /// <summary>The rules of the same artefacts whose test is <c>count(path) = 1</c>.</summary>
    public static TheoryData<string, CiiContext, string> ExactlyOncePaths { get; } = new()
    {
        { "CII-SR-009", CiiContext.DocumentContext, "ram:GuidelineSpecifiedDocumentContextParameter" },
        { "CII-SR-010", CiiContext.DocumentContext, "ram:GuidelineSpecifiedDocumentContextParameter/ram:ID" },
        { "CII-SR-014", CiiContext.Document, "ram:TypeCode" },
        { "CII-SR-069", CiiContext.ProductCharacteristics, "ram:Description" },
        { "CII-SR-072", CiiContext.ProductCharacteristics, "ram:Value" },
        { "CII-SR-439", CiiContext.LineAgreements, "ram:NetPriceProductTradePrice/ram:ChargeAmount" },
        { "CII-SR-454", CiiContext.LineSettlements, "ram:ApplicableTradeTax" },
    };

    /// <summary>The rules of the same artefacts that an earlier rule of their pattern always shadows.</summary>
    public static TheoryData<string, CiiContext, string> ShadowedPaths { get; } = new()
    {
        { "CII-SR-039", CiiContext.LineDocuments, "ram:IncludedNote" },
        { "CII-SR-040", CiiContext.LineDocuments, "ram:IncludedNote/ram:Content" },
        { "CII-SR-041", CiiContext.LineDocuments, "ram:IncludedNote/ram:SubjectCode" },
        { "CII-SR-042", CiiContext.LineDocuments, "ram:IncludedNote/ram:ID" },
        { "CII-SR-043", CiiContext.LineDocuments, "ram:IncludedNote/ram:Subject" },
        { "CII-SR-044", CiiContext.LineDocuments, "ram:IncludedNote/ram:ContentCode" },
        { "CII-DT-010", CiiContext.InvoiceTypeCode, "@listID" },
        { "CII-DT-011", CiiContext.InvoiceTypeCode, "@listAgencyID" },
        { "CII-DT-012", CiiContext.InvoiceTypeCode, "@listVersionID" },
    };

    public sealed class Forbidden
    {
        [Theory]
        [MemberData(nameof(ForbiddenPaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Holds_Where_The_Context_Carries_No_Forbidden_Path(string id, CiiContext context, string path)
        {
            _ = path;
            var root = RuleDocuments.Cii();
            ContextIn(root, context);

            Assert.Empty(Check(id, root));
        }

        [Theory]
        [MemberData(nameof(ForbiddenPaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Breaks_Once_For_The_Forbidden_Path(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, context), path);

            Assert.Single(Check(id, root));
        }

        [Fact]
        public void Points_At_The_Invoice_Line_Of_A_Forbidden_Element()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.Products), "ram:TradeName");

            Assert.Equal(["$.lines[0]"], Check("CII-SR-049", root));
        }

        [Fact]
        public void Points_At_The_Party_Of_A_Forbidden_Element()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.PostalAddresses), "ram:StreetName");

            Assert.Equal(["$.seller"], Check("CII-DT-088", root));
        }

        [Fact]
        public void Points_At_The_Invoice_For_An_Element_Of_No_Party_Or_Line()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.DocumentContext), "ram:TestIndicator");

            Assert.Equal(["$"], Check("CII-SR-002", root));
        }

        [Fact]
        public void Reports_Each_Invoice_Line_That_Breaks_It()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.Products), "ram:TradeName");
            var line = root.Descendants(Ram + "IncludedSupplyChainTradeLineItem").Single();
            line.AddAfterSelf(new XElement(line));

            Assert.Equal(["$.lines[0]", "$.lines[1]"], Check("CII-SR-049", root));
        }

        [Fact]
        public void Leaves_The_Identifiers_Of_An_Earlier_Context_To_It()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.NamedIdentifiers), "@schemeURI");

            Assert.Equal((1, 0), (Check("CII-DT-004", root).Count(), Check("CII-DT-104", root).Count()));
        }

        [Fact]
        public void Leaves_The_Additional_Documents_Of_The_Header_To_An_Earlier_Context()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.HeaderAdditionalDocuments), "ram:StatusCode");

            Assert.Empty(Check("CII-DT-016", root));
        }

        [Fact]
        public void Checks_The_Additional_Documents_Of_An_Invoice_Line()
        {
            var root = RuleDocuments.Cii();
            Carrying(ContextIn(root, CiiContext.LineSettlements), "ram:AdditionalReferencedDocument/ram:StatusCode");

            Assert.Equal(["$.lines[0]"], Check("CII-DT-016", root));
        }

        [Fact]
        public void Leaves_The_Vat_Total_Amount_Out_Of_The_Amounts() =>
            Assert.Empty(Check("CII-DT-031", RuleDocuments.Cii()));

        [Fact]
        public void Holds_For_A_Ubl_Invoice() =>
            Assert.All(CiiSyntaxRules.All.Values, rule => Assert.Empty(rule(RuleDocuments.Ubl().Input())));
    }

    public sealed class Counted
    {
        [Theory]
        [MemberData(nameof(AtMostOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        [MemberData(nameof(ExactlyOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Holds_Where_The_Context_Carries_The_Path_Once(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            Occurring(ContextIn(root, context), path, 1);

            Assert.Empty(Check(id, root));
        }

        [Theory]
        [MemberData(nameof(AtMostOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        [MemberData(nameof(ExactlyOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Breaks_Once_Where_The_Context_Carries_The_Path_Twice(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            Occurring(ContextIn(root, context), path, 2);

            Assert.Single(Check(id, root));
        }

        [Theory]
        [MemberData(nameof(AtMostOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Holds_Where_The_Context_Carries_No_Path_It_May_Carry(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            Occurring(ContextIn(root, context), path, 0);

            Assert.Empty(Check(id, root));
        }

        [Theory]
        [MemberData(nameof(ExactlyOncePaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Breaks_Once_Where_The_Context_Lacks_A_Path_It_Must_Carry(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            Occurring(ContextIn(root, context), path, 0);

            Assert.Single(Check(id, root));
        }

        [Fact]
        public void Points_At_The_Second_Occurrence()
        {
            var root = RuleDocuments.Cii();
            Occurring(ContextIn(root, CiiContext.HeaderAgreements), "ram:BuyerTradeParty/ram:DefinedTradeContact", 2);

            Assert.Equal(["$.buyer"], Check("CII-SR-456", root));
        }
    }

    public sealed class Shadowed
    {
        [Theory]
        [MemberData(nameof(ShadowedPaths), MemberType = typeof(CiiSyntaxRulesTests))]
        public void Never_Reports_A_Rule_An_Earlier_Rule_Shadows(string id, CiiContext context, string path)
        {
            var root = RuleDocuments.Cii();
            var element = ContextIn(root, context);
            if (path.StartsWith('@'))
            {
                Carrying(element, path);
            }
            else
            {
                Occurring(element, path, 2);
            }

            Assert.Empty(Check(id, root));
        }
    }

    /// <summary>The element of the context in the document, added where the minimal invoice lacks it.</summary>
    private static XElement ContextIn(XElement root, CiiContext context)
    {
        string[] transaction = ["rsm:SupplyChainTradeTransaction"];
        string[] line = [.. transaction, "ram:IncludedSupplyChainTradeLineItem"];
        string[] agreement = [.. transaction, "ram:ApplicableHeaderTradeAgreement"];
        string[] settlement = [.. transaction, "ram:ApplicableHeaderTradeSettlement"];
        string[] steps = context switch
        {
            CiiContext.Root => [],
            CiiContext.DocumentContext => ["rsm:ExchangedDocumentContext"],
            CiiContext.Document => ["rsm:ExchangedDocument"],
            CiiContext.DocumentNotes => ["rsm:ExchangedDocument", "ram:IncludedNote"],
            CiiContext.LineDocuments => [.. line, "ram:AssociatedDocumentLineDocument"],
            CiiContext.Products => [.. line, "ram:SpecifiedTradeProduct"],
            CiiContext.ProductCharacteristics => [.. line, "ram:SpecifiedTradeProduct", "ram:ApplicableProductCharacteristic"],
            CiiContext.LineAgreements => [.. line, "ram:SpecifiedLineTradeAgreement"],
            CiiContext.LineDeliveries => [.. line, "ram:SpecifiedLineTradeDelivery"],
            CiiContext.LineSettlements => [.. line, "ram:SpecifiedLineTradeSettlement"],
            CiiContext.LineTaxCategoryCodes => [.. line, "ram:SpecifiedLineTradeSettlement", "ram:ApplicableTradeTax", "ram:CategoryCode"],
            CiiContext.HeaderAgreements => agreement,
            CiiContext.HeaderAdditionalDocuments => [.. agreement, "ram:AdditionalReferencedDocument"],
            CiiContext.HeaderAttachments => [.. agreement, "ram:AdditionalReferencedDocument", "ram:AttachmentBinaryObject"],
            CiiContext.HeaderDeliveries => [.. transaction, "ram:ApplicableHeaderTradeDelivery"],
            CiiContext.HeaderSettlements => settlement,
            CiiContext.HeaderSummations => [.. settlement, "ram:SpecifiedTradeSettlementHeaderMonetarySummation"],
            CiiContext.PaymentMeans => [.. settlement, "ram:SpecifiedTradeSettlementPaymentMeans"],
            CiiContext.AllowanceCharges => [.. settlement, "ram:SpecifiedTradeAllowanceCharge"],
            CiiContext.PriceAllowances => [.. line, "ram:SpecifiedLineTradeAgreement", "ram:GrossPriceProductTradePrice", "ram:AppliedTradeAllowanceCharge"],
            CiiContext.DocumentContextParameters => ["rsm:ExchangedDocumentContext", "ram:GuidelineSpecifiedDocumentContextParameter"],
            CiiContext.Identifiers => [.. agreement, "ram:SellerTradeParty", "ram:SpecifiedTaxRegistration", "ram:ID"],
            CiiContext.NamedIdentifiers => ["rsm:ExchangedDocument", "ram:ID"],
            CiiContext.TypeCodes => [.. settlement, "ram:SpecifiedTradeSettlementPaymentMeans", "ram:TypeCode"],
            CiiContext.InvoiceTypeCode => ["rsm:ExchangedDocument", "ram:TypeCode"],
            CiiContext.ReferencedDocuments => [.. agreement, "ram:BuyerOrderReferencedDocument"],
            CiiContext.Amounts => [.. line, "ram:SpecifiedLineTradeAgreement", "ram:NetPriceProductTradePrice", "ram:ChargeAmount"],
            CiiContext.Quantities => [.. line, "ram:SpecifiedLineTradeDelivery", "ram:BilledQuantity"],
            CiiContext.TradeTaxes => [.. settlement, "ram:ApplicableTradeTax"],
            CiiContext.BillingPeriods => [.. settlement, "ram:BillingSpecifiedPeriod"],
            CiiContext.PostalAddresses => [.. agreement, "ram:SellerTradeParty", "ram:PostalTradeAddress"],
            _ => throw new ArgumentOutOfRangeException(nameof(context)),
        };

        return Steps(steps).Aggregate(root, ChildOrNew);
    }

    /// <summary>Adds the path below the element: each step taken where it exists and added where it does not, the attribute set on the last.</summary>
    private static void Carrying(XElement element, string path)
    {
        var parts = path.Split('@');
        var last = Steps(parts[0].Split('/', StringSplitOptions.RemoveEmptyEntries)).Aggregate(element, ChildOrNew);
        if (parts.Length > 1)
        {
            last.SetAttributeValue(parts[1], "x");
        }
    }

    /// <summary>Makes the path occur <paramref name="times"/> times below the element: the elements it reaches removed, then whole new chains added.</summary>
    private static void Occurring(XElement element, string path, int times)
    {
        var steps = Steps(path.Split('/')).ToList();
        steps.Aggregate<XName, IEnumerable<XElement>>([element], (elements, name) => elements.Elements(name)).Remove();
        for (var count = 0; count < times; count++)
        {
            element.Add(steps.AsEnumerable().Reverse().Aggregate<XName, XElement?>(null, (child, name) => new XElement(name, child)));
        }
    }

    /// <summary>The names prefixed steps stand for.</summary>
    private static IEnumerable<XName> Steps(IEnumerable<string> steps) => steps.Select(step => step.Split(':') switch
    {
        ["rsm", var local] => Rsm + local,
        ["ram", var local] => Ram + local,
        ["udt", var local] => Udt + local,
        _ => throw new ArgumentException($"The step '{step}' has no known prefix.", nameof(steps)),
    });

    /// <summary>The child of that name, added where there is none.</summary>
    private static XElement ChildOrNew(XElement parent, XName name)
    {
        var child = parent.Element(name);
        if (child is null)
        {
            child = new XElement(name);
            parent.Add(child);
        }

        return child;
    }
}
