// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The VAT category rules on the tax identifiers of the parties where an
/// invoice line (BR-x-02), a document level allowance (BR-x-03) or a
/// document level charge (BR-x-04) uses a category.
/// </summary>
/// <remarks>
/// UBL checks the invoice once; CII checks every line, allowance or charge
/// of the category under VAT. A finding points at the identifier that is
/// missing, or, for not subject to VAT, at the one that is there.
/// </remarks>
public static partial class VatCategoryRules
{
    private const string SellerVatIdentifierPath = "$.seller.vatIdentifier";
    private const string SellerTaxRepresentativeVatIdentifierPath = "$.sellerTaxRepresentative.vatIdentifier";
    private const string BuyerVatIdentifierPath = "$.buyer.vatIdentifier";

    // The scheme a CII tax registration takes for a tax registration identifier (BT-32).
    private const string CiiTaxRegistrationScheme = "FC";

    /// <summary>BR-S-02: an invoice with a line standard rated (S) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <remarks>UBL counts a line of the category under another tax scheme as one that breaks the rule.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS02(RuleInput input) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, StandardRated), input, CiiSellerInHeader)
            : UblParties(input, UblItemCategories(input), new UblCategory(StandardRated), new UblCategory(StandardRated, UnderVat: false), UblSellerUnderAnyScheme);

    /// <summary>BR-S-03: an invoice with a document level allowance standard rated (S) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS03(RuleInput input) => SellerIdentified(input, StandardRated, isCharge: false);

    /// <summary>BR-S-04: an invoice with a document level charge standard rated (S) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrS04(RuleInput input) => SellerIdentified(input, StandardRated, isCharge: true);

    /// <summary>BR-Z-02: an invoice with a line zero rated (Z) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ02(RuleInput input) => SellerIdentifiedOnLines(input, ZeroRated);

    /// <summary>BR-Z-03: an invoice with a document level allowance zero rated (Z) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ03(RuleInput input) => SellerIdentified(input, ZeroRated, isCharge: false);

    /// <summary>BR-Z-04: an invoice with a document level charge zero rated (Z) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrZ04(RuleInput input) => SellerIdentified(input, ZeroRated, isCharge: true);

    /// <summary>BR-E-02: an invoice with a line exempt from VAT (E) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE02(RuleInput input) => SellerIdentifiedOnLines(input, Exempt);

    /// <summary>BR-E-03: an invoice with a document level allowance exempt from VAT (E) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE03(RuleInput input) => SellerIdentified(input, Exempt, isCharge: false);

    /// <summary>BR-E-04: an invoice with a document level charge exempt from VAT (E) carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrE04(RuleInput input) => SellerIdentified(input, Exempt, isCharge: true);

    /// <summary>BR-AE-02: an invoice with a line under reverse charge (AE) identifies the seller and the buyer for tax.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe02(RuleInput input) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, ReverseCharge), input, CiiReverseChargeParties)
            : UblParties(input, UblItemCategories(input), new UblCategory(ReverseCharge), new UblCategory(ReverseCharge), UblReverseChargeParties);

    /// <summary>BR-AE-03: an invoice with a document level allowance under reverse charge (AE) identifies the seller and the buyer for tax.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe03(RuleInput input) => PartiesOfAllowanceOrCharge(input, ReverseCharge, isCharge: false, UblReverseChargeParties, CiiReverseChargeParties);

    /// <summary>BR-AE-04: an invoice with a document level charge under reverse charge (AE) identifies the seller and the buyer for tax.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrAe04(RuleInput input) => PartiesOfAllowanceOrCharge(input, ReverseCharge, isCharge: true, UblReverseChargeParties, CiiReverseChargeParties);

    /// <summary>BR-IC-02: an invoice with a line of intra-community supply (K) carries the VAT identifiers of the seller, or of the tax representative, and of the buyer.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc02(RuleInput input) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, IntraCommunity), input, CiiIntraCommunityParties)
            : UblParties(input, UblItemCategories(input), new UblCategory(IntraCommunity), new UblCategory(IntraCommunity), UblIntraCommunityParties);

    /// <summary>BR-IC-03: an invoice with a document level allowance of intra-community supply (K) carries the VAT identifiers of the seller, or of the tax representative, and of the buyer.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc03(RuleInput input) => PartiesOfAllowanceOrCharge(input, IntraCommunity, isCharge: false, UblIntraCommunityParties, CiiIntraCommunityParties);

    /// <summary>BR-IC-04: an invoice with a document level charge of intra-community supply (K) carries the VAT identifiers of the seller, or of the tax representative, and of the buyer.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIc04(RuleInput input) => PartiesOfAllowanceOrCharge(input, IntraCommunity, isCharge: true, UblIntraCommunityParties, CiiIntraCommunityParties);

    /// <summary>BR-IG-02: an invoice with a line of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg02(RuleInput input) => SellerIdentifiedOnLines(input, IgRuleCategory(input));

    /// <summary>BR-IG-03: an invoice with a document level allowance of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg03(RuleInput input) => SellerIdentified(input, IgRuleCategory(input), isCharge: false);

    /// <summary>BR-IG-04: an invoice with a document level charge of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IGIC (L) in UBL, IPSI (M) in CII.</summary>
    /// <remarks>UBL holds for a charge whose code is not exactly the category's.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIg04(RuleInput input) =>
        input.IsCii
            ? CiiParties(AllowanceChargeContexts(input, isCharge: true, Ipsi), input, CiiSellerInHeader)
            : UblParties(input, UblAllowanceChargeCategories(input, isCharge: true, documentLevelOnly: false), new UblCategory(Igic), new UblCategory(Igic, Trimmed: false), UblSellerUnderAnyScheme);

    /// <summary>BR-IP-02: an invoice with a line of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp02(RuleInput input) => SellerIdentifiedOnLines(input, IpRuleCategory(input));

    /// <summary>BR-IP-03: an invoice with a document level allowance of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp03(RuleInput input) => SellerIdentified(input, IpRuleCategory(input), isCharge: false);

    /// <summary>BR-IP-04: an invoice with a document level charge of the rule's category carries the seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier: IPSI (M) in UBL, IGIC (L) in CII.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrIp04(RuleInput input) => SellerIdentified(input, IpRuleCategory(input), isCharge: true);

    /// <summary>BR-G-02: an invoice with a line of export outside the EU (G) carries the VAT identifier of the seller or of the tax representative.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG02(RuleInput input) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, Export), input, CiiSellerAnywhere)
            : UblParties(input, UblItemCategories(input), new UblCategory(Export), new UblCategory(Export), UblSellerUnderVat);

    /// <summary>BR-G-03: an invoice with a document level allowance of export outside the EU (G) carries the VAT identifier of the seller or of the tax representative.</summary>
    /// <remarks>UBL counts an allowance of the category under any tax scheme as one that holds the rule.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG03(RuleInput input) => ExportSellerIdentified(input, isCharge: false);

    /// <summary>BR-G-04: an invoice with a document level charge of export outside the EU (G) carries the VAT identifier of the seller or of the tax representative.</summary>
    /// <remarks>UBL counts a charge of the category under any tax scheme as one that holds the rule.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrG04(RuleInput input) => ExportSellerIdentified(input, isCharge: true);

    /// <summary>BR-O-02: an invoice with a line not subject to VAT (O) carries no VAT identifier of the seller, the tax representative or the buyer.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO02(RuleInput input) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, NotSubject), input, CiiNotSubjectParties)
            : UblParties(input, UblItemCategories(input), new UblCategory(NotSubject), new UblCategory(NotSubject), UblNotSubjectParties);

    /// <summary>BR-O-03: an invoice with a document level allowance not subject to VAT (O) carries no VAT identifier of the seller, the tax representative or the buyer.</summary>
    /// <remarks>UBL looks only at the allowances of the document level, not at those of a line.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO03(RuleInput input) => NotSubjectUnidentified(input, isCharge: false);

    /// <summary>BR-O-04: an invoice with a document level charge not subject to VAT (O) carries no VAT identifier of the seller, the tax representative or the buyer.</summary>
    /// <remarks>UBL looks only at the charges of the document level, not at those of a line.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrO04(RuleInput input) => NotSubjectUnidentified(input, isCharge: true);

    /// <summary>The rules BR-x-02 of Z, E, IGIC and IPSI: a line of the category asks for the seller to be identified.</summary>
    private static IEnumerable<string> SellerIdentifiedOnLines(RuleInput input, string code) =>
        input.IsCii
            ? CiiParties(CiiLineContexts(input, code), input, CiiSellerInHeader)
            : UblParties(input, UblItemCategories(input), new UblCategory(code), new UblCategory(code), UblSellerUnderAnyScheme);

    /// <summary>The rules BR-x-03 and BR-x-04 of S, Z, E, IGIC and IPSI: an allowance or charge of the category, anywhere, asks for the seller to be identified.</summary>
    private static IEnumerable<string> SellerIdentified(RuleInput input, string code, bool isCharge) =>
        PartiesOfAllowanceOrCharge(input, code, isCharge, UblSellerUnderAnyScheme, CiiSellerInHeader);

    /// <summary>BR-G-03 and BR-G-04: in UBL, an allowance or charge of the category under any tax scheme meets the rule if the seller is identified, one under VAT breaks it if not.</summary>
    private static IEnumerable<string> ExportSellerIdentified(RuleInput input, bool isCharge) =>
        input.IsCii
            ? CiiParties(AllowanceChargeContexts(input, isCharge, Export), input, CiiSellerAnywhere)
            : UblParties(input, UblAllowanceChargeCategories(input, isCharge, documentLevelOnly: false), new UblCategory(Export, UnderVat: false), new UblCategory(Export), UblSellerUnderVat);

    /// <summary>BR-O-03 and BR-O-04: in UBL only an allowance or charge of the document level counts.</summary>
    private static IEnumerable<string> NotSubjectUnidentified(RuleInput input, bool isCharge) =>
        input.IsCii
            ? CiiParties(AllowanceChargeContexts(input, isCharge, NotSubject), input, CiiNotSubjectParties)
            : UblParties(input, UblAllowanceChargeCategories(input, isCharge, documentLevelOnly: true), new UblCategory(NotSubject), new UblCategory(NotSubject), UblNotSubjectParties);

    /// <summary>An allowance or charge of the category, anywhere and in either syntax, asks for what <paramref name="ublMissing"/> or <paramref name="ciiMissing"/> checks.</summary>
    private static IEnumerable<string> PartiesOfAllowanceOrCharge(RuleInput input, string code, bool isCharge, Func<RuleInput, string?> ublMissing, Func<RuleInput, string?> ciiMissing) =>
        input.IsCii
            ? CiiParties(AllowanceChargeContexts(input, isCharge, code), input, ciiMissing)
            : UblParties(input, UblAllowanceChargeCategories(input, isCharge, documentLevelOnly: false), new UblCategory(code), new UblCategory(code), ublMissing);

    /// <summary>
    /// A UBL rule of the parties: it holds where none of <paramref name="categories"/>
    /// is one <paramref name="guard"/> selects, or where one <paramref name="required"/>
    /// selects is and nothing is missing. A finding points at what is missing,
    /// or at the seller's VAT identifier where nothing is.
    /// </summary>
    private static IEnumerable<string> UblParties(RuleInput input, IEnumerable<XElement> categories, UblCategory required, UblCategory guard, Func<RuleInput, string?> missing)
    {
        ArgumentNullException.ThrowIfNull(input);

        var candidates = categories.ToList();
        if (!candidates.Any(guard.Matches))
        {
            return [];
        }

        var missingAt = missing(input);

        return candidates.Any(required.Matches) && missingAt is null ? [] : [missingAt ?? SellerVatIdentifierPath];
    }

    /// <summary>A CII rule of the parties: every context breaks it where <paramref name="missing"/> finds something missing.</summary>
    private static IEnumerable<string> CiiParties(IEnumerable<RuleContext> contexts, RuleInput input, Func<RuleInput, string?> missing)
    {
        ArgumentNullException.ThrowIfNull(input);

        return missing(input) is { } path ? contexts.Select(_ => path) : [];
    }

    /// <summary>The seller's tax identifier under any tax scheme, or the tax representative's VAT identifier; the path of what is missing.</summary>
    private static string? UblSellerUnderAnyScheme(RuleInput input) =>
        UblSellerHasTaxIdentifier(input, underVat: false) || UblRepresentativeHasVatIdentifier(input) ? null : SellerVatIdentifierPath;

    /// <summary>The seller's or the tax representative's VAT identifier; the path of what is missing.</summary>
    private static string? UblSellerUnderVat(RuleInput input) =>
        UblSellerHasTaxIdentifier(input, underVat: true) || UblRepresentativeHasVatIdentifier(input) ? null : SellerVatIdentifierPath;

    /// <summary>The seller's tax identifier under any tax scheme or the tax representative's VAT identifier, and the buyer's VAT identifier or legal registration identifier; the path of what is missing.</summary>
    private static string? UblReverseChargeParties(RuleInput input) =>
        UblSellerUnderAnyScheme(input)
        ?? (UblBuyerParties(input).Elements(Cac + "PartyTaxScheme").Where(IsUblVat).Elements(Cbc + "CompanyID").Any()
            || UblBuyerParties(input).Elements(Cac + "PartyLegalEntity").Elements(Cbc + "CompanyID").Any()
                ? null
                : BuyerVatIdentifierPath);

    /// <summary>The seller's or the tax representative's VAT identifier, and the buyer's; the path of what is missing.</summary>
    private static string? UblIntraCommunityParties(RuleInput input) =>
        UblSellerUnderVat(input)
        ?? (UblBuyerParties(input).Elements(Cac + "PartyTaxScheme").Where(IsUblVat).Elements(Cbc + "CompanyID").Any() ? null : BuyerVatIdentifierPath);

    /// <summary>No VAT identifier of the seller, the tax representative or the buyer; the path of the first that is there.</summary>
    private static string? UblNotSubjectParties(RuleInput input) =>
        UblSellerHasTaxIdentifier(input, underVat: true) ? SellerVatIdentifierPath
        : UblRepresentativeHasVatIdentifier(input) ? SellerTaxRepresentativeVatIdentifierPath
        : UblBuyerParties(input).Elements(Cac + "PartyTaxScheme").Where(IsUblVat).Elements(Cbc + "CompanyID").Any() ? BuyerVatIdentifierPath
        : null;

    /// <summary>Whether a seller, anywhere, carries a tax identifier: under VAT, or with <paramref name="underVat"/> false under any tax scheme.</summary>
    private static bool UblSellerHasTaxIdentifier(RuleInput input, bool underVat) =>
        input.Root.Descendants(Cac + "AccountingSupplierParty").Elements(Cac + "Party").Elements(Cac + "PartyTaxScheme")
            .Where(scheme => !underVat || IsUblVat(scheme))
            .Elements(Cbc + "CompanyID")
            .Any();

    /// <summary>Whether a tax representative, anywhere, carries a VAT identifier.</summary>
    private static bool UblRepresentativeHasVatIdentifier(RuleInput input) =>
        input.Root.Descendants(Cac + "TaxRepresentativeParty").Elements(Cac + "PartyTaxScheme").Where(IsUblVat).Elements(Cbc + "CompanyID").Any();

    /// <summary>The parties of every buyer, anywhere.</summary>
    private static IEnumerable<XElement> UblBuyerParties(RuleInput input) =>
        input.Root.Descendants(Cac + "AccountingCustomerParty").Elements(Cac + "Party");

    /// <summary>The seller's VAT identifier or tax registration identifier, or the tax representative's VAT identifier, of the header agreement; the path of what is missing.</summary>
    private static string? CiiSellerInHeader(RuleInput input) =>
        CiiHasRegistration(CiiHeaderParties(input, "SellerTradeParty"), CiiVatRegistrationScheme, CiiTaxRegistrationScheme)
        || CiiHasRegistration(CiiHeaderParties(input, "SellerTaxRepresentativeTradeParty"), CiiVatRegistrationScheme)
            ? null
            : SellerVatIdentifierPath;

    /// <summary>The VAT identifier of a seller or a tax representative, anywhere; the path of what is missing.</summary>
    private static string? CiiSellerAnywhere(RuleInput input) =>
        CiiHasRegistration(CiiPartiesNamed(input, "SellerTradeParty"), CiiVatRegistrationScheme)
        || CiiHasRegistration(CiiPartiesNamed(input, "SellerTaxRepresentativeTradeParty"), CiiVatRegistrationScheme)
            ? null
            : SellerVatIdentifierPath;

    /// <summary>The VAT identifier of a seller or a tax representative, and of a buyer, anywhere; the path of what is missing.</summary>
    private static string? CiiIntraCommunityParties(RuleInput input) =>
        CiiSellerAnywhere(input)
        ?? (CiiHasRegistration(CiiPartiesNamed(input, "BuyerTradeParty"), CiiVatRegistrationScheme) ? null : BuyerVatIdentifierPath);

    /// <summary>The VAT identifier or tax registration identifier of a seller, or the VAT identifier of a tax representative, and the VAT identifier or legal registration identifier of a buyer, anywhere; the path of what is missing.</summary>
    private static string? CiiReverseChargeParties(RuleInput input)
    {
        var sellerIdentified = CiiHasRegistration(CiiPartiesNamed(input, "SellerTradeParty"), CiiVatRegistrationScheme, CiiTaxRegistrationScheme)
            || CiiHasRegistration(CiiPartiesNamed(input, "SellerTaxRepresentativeTradeParty"), CiiVatRegistrationScheme);
        var buyers = CiiPartiesNamed(input, "BuyerTradeParty").ToList();
        var buyerIdentified = CiiHasRegistration(buyers, CiiVatRegistrationScheme) || buyers.Elements(Ram + "SpecifiedLegalOrganization").Elements(Ram + "ID").Any();

        return !sellerIdentified ? SellerVatIdentifierPath : !buyerIdentified ? BuyerVatIdentifierPath : null;
    }

    /// <summary>No VAT identifier of the seller or the tax representative of the header agreement, or of a buyer anywhere; the path of the first that is there.</summary>
    private static string? CiiNotSubjectParties(RuleInput input) =>
        CiiHasRegistration(CiiHeaderParties(input, "SellerTradeParty"), CiiVatRegistrationScheme) ? SellerVatIdentifierPath
        : CiiHasRegistration(CiiHeaderParties(input, "SellerTaxRepresentativeTradeParty"), CiiVatRegistrationScheme) ? SellerTaxRepresentativeVatIdentifierPath
        : CiiHasRegistration(CiiPartiesNamed(input, "BuyerTradeParty"), CiiVatRegistrationScheme) ? BuyerVatIdentifierPath
        : null;

    /// <summary>Whether any of the parties carries a tax registration in one of <paramref name="schemes"/>, as <c>ram:SpecifiedTaxRegistration/ram:ID[@schemeID = ('VA', 'FC')]</c> selects it.</summary>
    private static bool CiiHasRegistration(IEnumerable<XElement> parties, params string[] schemes) =>
        parties.Elements(Ram + "SpecifiedTaxRegistration").Elements(Ram + "ID")
            .Any(id => id.Attribute(SchemeIdAttribute) is { } scheme && schemes.Contains(scheme.Value, StringComparer.Ordinal));

    /// <summary>The CII parties of the name, anywhere, as <c>//ram:SellerTradeParty</c> selects them.</summary>
    private static IEnumerable<XElement> CiiPartiesNamed(RuleInput input, string name) => input.Root.Descendants(Ram + name);

    /// <summary>The CII parties of the name in the header agreement, as <c>/rsm:CrossIndustryInvoice/rsm:SupplyChainTradeTransaction/ram:ApplicableHeaderTradeAgreement/ram:SellerTradeParty</c> selects them.</summary>
    private static IEnumerable<XElement> CiiHeaderParties(RuleInput input, string name) =>
        input.Root.Elements(Rsm + "SupplyChainTradeTransaction").Elements(Ram + "ApplicableHeaderTradeAgreement").Elements(Ram + name);
}
