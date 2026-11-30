// SPDX-License-Identifier: AGPL-3.0-or-later

using Homeport.Modules.EInvoicing.Domain.Rules;

namespace Homeport.Modules.EInvoicing.Domain.Tests.Unit.Rules;

public sealed partial class XRechnungRulesTests
{
    public sealed class BrDe2
    {
        [Fact]
        public void Holds_For_A_Seller_With_A_Contact() => Assert.Empty(XRechnungRules.BrDe2(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Without_A_Contact() => Assert.Equal(["$.seller.contact"], XRechnungRules.BrDe2(RuleDocuments.Ubl().Without("Contact").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Seller_Without_A_Contact() => Assert.Equal(["$.seller.contact"], XRechnungRules.BrDe2(RuleDocuments.Cii().Without("DefinedTradeContact").Input()));
    }

    public sealed class BrDe3
    {
        [Fact]
        public void Holds_For_A_Seller_With_A_City() => Assert.Empty(XRechnungRules.BrDe3(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Without_A_City() =>
            Assert.Equal(["$.seller.postalAddress.city"], XRechnungRules.BrDe3(RuleDocuments.Ubl().Without("AccountingSupplierParty/Party/PostalAddress/CityName").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Seller_With_A_Blank_City() =>
            Assert.Equal(["$.seller.postalAddress.city"], XRechnungRules.BrDe3(RuleDocuments.Cii().Set("SellerTradeParty/PostalTradeAddress/CityName", " ").Input()));
    }

    public sealed class BrDe4
    {
        [Fact]
        public void Holds_For_A_Seller_With_A_Post_Code() => Assert.Empty(XRechnungRules.BrDe4(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Seller_Without_A_Post_Code() =>
            Assert.Equal(["$.seller.postalAddress.postCode"], XRechnungRules.BrDe4(RuleDocuments.Ubl().Without("AccountingSupplierParty/Party/PostalAddress/PostalZone").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Seller_Without_A_Post_Code() =>
            Assert.Equal(["$.seller.postalAddress.postCode"], XRechnungRules.BrDe4(RuleDocuments.Cii().Without("SellerTradeParty/PostalTradeAddress/PostcodeCode").Input()));
    }

    public sealed class BrDe5
    {
        [Fact]
        public void Holds_For_A_Contact_With_A_Name() => Assert.Empty(XRechnungRules.BrDe5(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Cii_Contact_With_A_Department_Only() =>
            Assert.Empty(XRechnungRules.BrDe5(RuleDocuments.Cii().Without("DefinedTradeContact/PersonName").With("DefinedTradeContact", "<ram:DepartmentName>Sales</ram:DepartmentName>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Contact_Without_A_Name() =>
            Assert.Equal(["$.seller.contact.contactPoint"], XRechnungRules.BrDe5(RuleDocuments.Ubl().Without("Contact/Name").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Contact_Without_A_Name() =>
            Assert.Equal(["$.seller.contact.contactPoint"], XRechnungRules.BrDe5(RuleDocuments.Cii().Without("DefinedTradeContact/PersonName").Input()));
    }

    public sealed class BrDe6
    {
        [Fact]
        public void Holds_For_A_Contact_With_A_Telephone_Number() => Assert.Empty(XRechnungRules.BrDe6(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Contact_Without_A_Telephone_Number() =>
            Assert.Equal(["$.seller.contact.telephoneNumber"], XRechnungRules.BrDe6(RuleDocuments.Ubl().Without("Contact/Telephone").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Contact_Without_A_Telephone_Number() =>
            Assert.Equal(["$.seller.contact.telephoneNumber"], XRechnungRules.BrDe6(RuleDocuments.Cii().Without("TelephoneUniversalCommunication").Input()));
    }

    public sealed class BrDe7
    {
        [Fact]
        public void Holds_For_A_Contact_With_An_Email_Address() => Assert.Empty(XRechnungRules.BrDe7(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Contact_Without_An_Email_Address() =>
            Assert.Equal(["$.seller.contact.emailAddress"], XRechnungRules.BrDe7(RuleDocuments.Ubl().Without("Contact/ElectronicMail").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Contact_Without_An_Email_Address() =>
            Assert.Equal(["$.seller.contact.emailAddress"], XRechnungRules.BrDe7(RuleDocuments.Cii().Without("EmailURIUniversalCommunication").Input()));
    }

    public sealed class BrDe8
    {
        [Fact]
        public void Holds_For_A_Buyer_With_A_City() => Assert.Empty(XRechnungRules.BrDe8(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Buyer_Without_A_City() =>
            Assert.Equal(["$.buyer.postalAddress.city"], XRechnungRules.BrDe8(RuleDocuments.Ubl().Without("AccountingCustomerParty/Party/PostalAddress/CityName").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Buyer_Without_A_City() =>
            Assert.Equal(["$.buyer.postalAddress.city"], XRechnungRules.BrDe8(RuleDocuments.Cii().Without("BuyerTradeParty/PostalTradeAddress/CityName").Input()));
    }

    public sealed class BrDe9
    {
        [Fact]
        public void Holds_For_A_Buyer_With_A_Post_Code() => Assert.Empty(XRechnungRules.BrDe9(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Buyer_Without_A_Post_Code() =>
            Assert.Equal(["$.buyer.postalAddress.postCode"], XRechnungRules.BrDe9(RuleDocuments.Ubl().Without("AccountingCustomerParty/Party/PostalAddress/PostalZone").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Buyer_Without_A_Post_Code() =>
            Assert.Equal(["$.buyer.postalAddress.postCode"], XRechnungRules.BrDe9(RuleDocuments.Cii().Without("BuyerTradeParty/PostalTradeAddress/PostcodeCode").Input()));
    }

    public sealed class BrDe10
    {
        private const string UblAddressWithoutCity = "<cac:DeliveryLocation><cac:Address><cbc:PostalZone>50667</cbc:PostalZone><cac:Country><cbc:IdentificationCode>DE</cbc:IdentificationCode></cac:Country></cac:Address></cac:DeliveryLocation>";

        [Fact]
        public void Holds_Without_A_Deliver_To_Address() => Assert.Empty(XRechnungRules.BrDe10(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Holds_For_A_Cii_Deliver_To_Address_With_A_City() =>
            Assert.Empty(XRechnungRules.BrDe10(RuleDocuments.Cii().With("ApplicableHeaderTradeDelivery", "<ram:ShipToTradeParty><ram:PostalTradeAddress><ram:CityName>Köln</ram:CityName><ram:CountryID>DE</ram:CountryID></ram:PostalTradeAddress></ram:ShipToTradeParty>").Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Deliver_To_Address_Without_A_City() =>
            Assert.Equal(["$.deliveryInformation.deliverToAddress.city"], XRechnungRules.BrDe10(RuleDocuments.Ubl().With("Delivery", UblAddressWithoutCity).Input()));
    }

    public sealed class BrDe11
    {
        [Fact]
        public void Holds_Without_A_Deliver_To_Address() => Assert.Empty(XRechnungRules.BrDe11(RuleDocuments.Cii().Input()));

        [Fact]
        public void Holds_For_A_Ubl_Deliver_To_Address_With_A_Post_Code() =>
            Assert.Empty(XRechnungRules.BrDe11(RuleDocuments.Ubl().With("Delivery", "<cac:DeliveryLocation><cac:Address><cbc:PostalZone>50667</cbc:PostalZone><cac:Country><cbc:IdentificationCode>DE</cbc:IdentificationCode></cac:Country></cac:Address></cac:DeliveryLocation>").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Deliver_To_Address_Without_A_Post_Code() =>
            Assert.Equal(["$.deliveryInformation.deliverToAddress.postCode"], XRechnungRules.BrDe11(RuleDocuments.Cii().With("ApplicableHeaderTradeDelivery", "<ram:ShipToTradeParty><ram:PostalTradeAddress><ram:CityName>Köln</ram:CityName><ram:CountryID>DE</ram:CountryID></ram:PostalTradeAddress></ram:ShipToTradeParty>").Input()));
    }

    public sealed class BrDe27
    {
        [Fact]
        public void Holds_For_A_Telephone_Number_With_Digits() => Assert.Empty(XRechnungRules.BrDe27(RuleDocuments.Ubl().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Telephone_Number_Of_Two_Digits() =>
            Assert.Equal(["$.seller.contact.telephoneNumber"], XRechnungRules.BrDe27(RuleDocuments.Ubl().Set("Contact/Telephone", "12").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Contact_Without_A_Telephone_Number() =>
            Assert.Equal(["$.seller.contact.telephoneNumber"], XRechnungRules.BrDe27(RuleDocuments.Cii().Without("TelephoneUniversalCommunication").Input()));
    }

    public sealed class BrDe28
    {
        [Fact]
        public void Holds_For_An_Email_Address() => Assert.Empty(XRechnungRules.BrDe28(RuleDocuments.Cii().Input()));

        [Fact]
        public void Breaks_For_A_Ubl_Domain_Without_A_Point() =>
            Assert.Equal(["$.seller.contact.emailAddress"], XRechnungRules.BrDe28(RuleDocuments.Ubl().Set("Contact/ElectronicMail", "sales@seller").Input()));

        [Fact]
        public void Breaks_For_A_Cii_Address_With_A_Space() =>
            Assert.Equal(["$.seller.contact.emailAddress"], XRechnungRules.BrDe28(RuleDocuments.Cii().Set("EmailURIUniversalCommunication/URIID", "sales @seller.example").Input()));
    }
}
