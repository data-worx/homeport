// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class VatCategoryRulesTests
{
    private const string UblLineCategory = "ClassifiedTaxCategory";
    private const string UblBreakdown = "TaxSubtotal";
    private const string UblBreakdownCategory = "TaxSubtotal/TaxCategory";
    private const string UblSellerTaxScheme = "AccountingSupplierParty/Party/PartyTaxScheme";
    private const string CiiLineTax = "SpecifiedLineTradeSettlement/ApplicableTradeTax";
    private const string CiiHeaderTax = "ApplicableHeaderTradeSettlement/ApplicableTradeTax";
    private const string CiiHeaderSettlement = "ApplicableHeaderTradeSettlement";
    private const string CiiSellerRegistration = "SellerTradeParty/SpecifiedTaxRegistration";

    private const string UblBuyerVatIdentifier = "<cac:PartyTaxScheme><cbc:CompanyID>FR12345678901</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme>";
    private const string UblTaxRepresentative = "<cac:TaxRepresentativeParty><cac:PartyTaxScheme><cbc:CompanyID>DE987654321</cbc:CompanyID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:PartyTaxScheme></cac:TaxRepresentativeParty>";
    private const string CiiBuyerVatIdentifier = "<ram:SpecifiedTaxRegistration><ram:ID schemeID=\"VA\">FR12345678901</ram:ID></ram:SpecifiedTaxRegistration>";
    private const string UblExemptionReason = "<cbc:TaxExemptionReason>Exempt</cbc:TaxExemptionReason>";
    private const string CiiExemptionReason = "<ram:ExemptionReason>Exempt</ram:ExemptionReason>";

    /// <summary>The minimal UBL invoice with its line and its VAT breakdown of <paramref name="code"/> at <paramref name="rate"/>; without a rate for none.</summary>
    private static XElement Ubl(string code, string? rate = "0")
    {
        var root = RuleDocuments.Ubl().Set($"{UblLineCategory}/ID", code).Set($"{UblBreakdownCategory}/ID", code);

        return rate is null
            ? root.Without($"{UblLineCategory}/Percent").Without($"{UblBreakdownCategory}/Percent")
            : root.Set($"{UblLineCategory}/Percent", rate).Set($"{UblBreakdownCategory}/Percent", rate);
    }

    /// <summary>The minimal CII invoice with its line trade tax and its header trade tax of <paramref name="code"/> at <paramref name="rate"/>; without a rate for none.</summary>
    private static XElement Cii(string code, string? rate = "0")
    {
        var root = RuleDocuments.Cii().Set($"{CiiLineTax}/CategoryCode", code).Set($"{CiiHeaderTax}/CategoryCode", code);

        return rate is null
            ? root.Without($"{CiiLineTax}/RateApplicablePercent").Without($"{CiiHeaderTax}/RateApplicablePercent")
            : root.Set($"{CiiLineTax}/RateApplicablePercent", rate).Set($"{CiiHeaderTax}/RateApplicablePercent", rate);
    }

    /// <summary>A UBL document level allowance or charge of <paramref name="code"/> under VAT.</summary>
    private static string UblAllowance(string code, string? rate = "0", bool isCharge = false, string amount = "0") =>
        $"<cac:AllowanceCharge><cbc:ChargeIndicator>{(isCharge ? "true" : "false")}</cbc:ChargeIndicator><cbc:Amount currencyID=\"EUR\">{amount}</cbc:Amount>"
        + $"<cac:TaxCategory><cbc:ID>{code}</cbc:ID>{(rate is null ? string.Empty : $"<cbc:Percent>{rate}</cbc:Percent>")}<cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory></cac:AllowanceCharge>";

    /// <summary>A CII document level allowance or charge of <paramref name="code"/> under VAT.</summary>
    private static string CiiAllowance(string code, string? rate = "0", bool isCharge = false, string amount = "0") =>
        $"<ram:SpecifiedTradeAllowanceCharge><ram:ChargeIndicator><udt:Indicator>{(isCharge ? "true" : "false")}</udt:Indicator></ram:ChargeIndicator><ram:ActualAmount>{amount}</ram:ActualAmount>"
        + $"<ram:CategoryTradeTax><ram:TypeCode>VAT</ram:TypeCode><ram:CategoryCode>{code}</ram:CategoryCode>{(rate is null ? string.Empty : $"<ram:RateApplicablePercent>{rate}</ram:RateApplicablePercent>")}</ram:CategoryTradeTax></ram:SpecifiedTradeAllowanceCharge>";

    /// <summary>A second UBL VAT breakdown of <paramref name="code"/>.</summary>
    private static string UblSubtotal(string code) =>
        $"<cac:TaxSubtotal><cbc:TaxableAmount currencyID=\"EUR\">0</cbc:TaxableAmount><cbc:TaxAmount currencyID=\"EUR\">0</cbc:TaxAmount><cac:TaxCategory><cbc:ID>{code}</cbc:ID><cac:TaxScheme><cbc:ID>VAT</cbc:ID></cac:TaxScheme></cac:TaxCategory></cac:TaxSubtotal>";
}
