// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>The rules of XRechnung on the parties: the seller's contact, and the city and post code of every address.</summary>
public static partial class XRechnungRules
{
    // The number of digits BR-DE-27 expects in a telephone number.
    private const int TelephoneDigits = 3;

    // $XR-EMAIL-REGEX: one @, with no whitespace, @ or point next to it and a point after it.
    private static readonly Regex EmailAddress = new(@"\A[^@ \t\n\r]+@([^@. \t\n\r]+\.)+[^@. \t\n\r]+\z", RegexOptions.CultureInvariant);

    /// <summary>BR-DE-2: the seller carries a contact (BG-6).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe2(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var sellers = input.IsCii
            ? HeaderAgreement(input)?.Elements(Ram + "SellerTradeParty") ?? []
            : input.Root.Elements(Cac + "AccountingSupplierParty");

        return sellers
            .Where(seller => input.IsCii ? seller.Element(Ram + "DefinedTradeContact") is null : !seller.Elements(Cac + "Party").Elements(Cac + "Contact").Any())
            .Select(_ => "$.seller.contact");
    }

    /// <summary>BR-DE-3: the postal address of the seller carries a city (BT-37).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe3(RuleInput input) => AddressesLacking(input, SellerAddresses, "CityName", "CityName", "$.seller.postalAddress.city");

    /// <summary>BR-DE-4: the postal address of the seller carries a post code (BT-38).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe4(RuleInput input) => AddressesLacking(input, SellerAddresses, "PostalZone", "PostcodeCode", "$.seller.postalAddress.postCode");

    /// <summary>BR-DE-5: the seller's contact carries a contact point (BT-41).</summary>
    /// <remarks>CII accepts a person's or a department's name.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe5(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return SellerContacts(input)
            .Where(contact => !AnyNotBlank(input.IsCii
                ? contact.Elements(Ram + "PersonName").Concat(contact.Elements(Ram + "DepartmentName"))
                : contact.Elements(Cbc + "Name")))
            .Select(_ => "$.seller.contact.contactPoint");
    }

    /// <summary>BR-DE-6: the seller's contact carries a telephone number (BT-42).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe6(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return SellerContacts(input).Where(contact => !AnyNotBlank(TelephonesOf(input, contact))).Select(_ => "$.seller.contact.telephoneNumber");
    }

    /// <summary>BR-DE-7: the seller's contact carries an email address (BT-43).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe7(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return SellerContacts(input).Where(contact => !AnyNotBlank(EmailsOf(input, contact))).Select(_ => "$.seller.contact.emailAddress");
    }

    /// <summary>BR-DE-8: the postal address of the buyer carries a city (BT-52).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe8(RuleInput input) => AddressesLacking(input, BuyerAddresses, "CityName", "CityName", "$.buyer.postalAddress.city");

    /// <summary>BR-DE-9: the postal address of the buyer carries a post code (BT-53).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe9(RuleInput input) => AddressesLacking(input, BuyerAddresses, "PostalZone", "PostcodeCode", "$.buyer.postalAddress.postCode");

    /// <summary>BR-DE-10: a deliver to address (BG-15) carries a city (BT-77).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe10(RuleInput input) => AddressesLacking(input, DeliverToAddresses, "CityName", "CityName", "$.deliveryInformation.deliverToAddress.city");

    /// <summary>BR-DE-11: a deliver to address (BG-15) carries a post code (BT-78).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe11(RuleInput input) => AddressesLacking(input, DeliverToAddresses, "PostalZone", "PostcodeCode", "$.deliveryInformation.deliverToAddress.postCode");

    /// <summary>BR-DE-27: the seller's contact telephone number (BT-42) holds at least three digits.</summary>
    /// <remarks>A contact without a telephone number breaks it as well, as the schematron tests it.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe27(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return SellerContacts(input)
            .Where(contact => NormalizedFirst(TelephonesOf(input, contact)).Count(char.IsAsciiDigit) < TelephoneDigits)
            .Select(_ => "$.seller.contact.telephoneNumber");
    }

    /// <summary>BR-DE-28: the seller's contact email address (BT-43) has the form of an email address.</summary>
    /// <remarks>A contact without an email address breaks it as well, as the schematron tests it.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe28(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return SellerContacts(input)
            .Where(contact => !EmailAddress.IsMatch(NormalizedFirst(EmailsOf(input, contact))))
            .Select(_ => "$.seller.contact.emailAddress");
    }

    /// <summary>The paths of the addresses that carry no child <paramref name="ubl"/> or <paramref name="cii"/> that is not blank.</summary>
    private static IEnumerable<string> AddressesLacking(RuleInput input, Func<RuleInput, IEnumerable<XElement>> addresses, string ubl, string cii, string path)
    {
        ArgumentNullException.ThrowIfNull(input);

        var name = input.IsCii ? Ram + cii : Cbc + ubl;

        return addresses(input).Where(address => !AnyNotBlank(address.Elements(name))).Select(_ => path);
    }

    /// <summary>The postal addresses of the seller.</summary>
    private static IEnumerable<XElement> SellerAddresses(RuleInput input) => input.IsCii
        ? Path(HeaderAgreement(input), Ram, "SellerTradeParty", "PostalTradeAddress")
        : input.Root.Elements(Cac + "AccountingSupplierParty").Elements(Cac + "Party").Elements(Cac + "PostalAddress");

    /// <summary>The postal addresses of the buyer.</summary>
    private static IEnumerable<XElement> BuyerAddresses(RuleInput input) => input.IsCii
        ? Path(HeaderAgreement(input), Ram, "BuyerTradeParty", "PostalTradeAddress")
        : input.Root.Elements(Cac + "AccountingCustomerParty").Elements(Cac + "Party").Elements(Cac + "PostalAddress");

    /// <summary>The deliver to addresses of the header.</summary>
    private static IEnumerable<XElement> DeliverToAddresses(RuleInput input) => input.IsCii
        ? Path(HeaderDelivery(input), Ram, "ShipToTradeParty", "PostalTradeAddress")
        : input.Root.Elements(Cac + "Delivery").Elements(Cac + "DeliveryLocation").Elements(Cac + "Address");

    /// <summary>The contacts of the seller.</summary>
    private static IEnumerable<XElement> SellerContacts(RuleInput input) => input.IsCii
        ? Path(HeaderAgreement(input), Ram, "SellerTradeParty", "DefinedTradeContact")
        : input.Root.Elements(Cac + "AccountingSupplierParty").Elements(Cac + "Party").Elements(Cac + "Contact");

    /// <summary>The telephone numbers of a contact.</summary>
    private static IEnumerable<XElement> TelephonesOf(RuleInput input, XElement contact) => input.IsCii
        ? Path(contact, Ram, "TelephoneUniversalCommunication", "CompleteNumber")
        : contact.Elements(Cbc + "Telephone");

    /// <summary>The email addresses of a contact.</summary>
    private static IEnumerable<XElement> EmailsOf(RuleInput input, XElement contact) => input.IsCii
        ? Path(contact, Ram, "EmailURIUniversalCommunication", "URIID")
        : contact.Elements(Cbc + "ElectronicMail");
}
