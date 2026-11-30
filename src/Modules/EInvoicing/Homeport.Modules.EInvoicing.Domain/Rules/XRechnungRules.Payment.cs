// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using static Homeport.Modules.EInvoicing.Domain.Rules.RuleXml;

namespace Homeport.Modules.EInvoicing.Domain.Rules;

/// <summary>
/// The rules of XRechnung on the payment instructions (BG-16): which group a
/// payment means of a credit transfer, a card payment or a direct debit
/// carries, and the IBANs of SEPA payments.
/// </summary>
/// <remarks>
/// Each syntax repeats the payment means, and the schematron checks every
/// one whose code, its whitespace normalised, names the kind of payment.
/// CII has no element for the direct debit (BG-19): its mandate reference
/// (BT-89) and creditor identifier (BT-90) lie in the header settlement, so
/// the rules ask for them there.
/// </remarks>
public static partial class XRechnungRules
{
    // The payment means type codes (UNCL 4461) of a SEPA credit transfer and of a SEPA direct debit.
    private const string SepaCreditTransfer = "58";
    private const string SepaDirectDebit = "59";

    // The scheme of a party identifier that is a SEPA creditor identifier (BT-90) in UBL.
    private const string SepaScheme = "SEPA";

    // The modulus and remainder of the check digits of an IBAN (ISO 13616).
    private const int IbanModulus = 97;
    private const int IbanRemainder = 1;

    // The payment means type codes of a card payment.
    private static readonly string[] CardPaymentCodes = ["48", "54", "55"];

    // $XR-IBAN-REGEX: the structure of an IBAN.
    private static readonly Regex IbanStructure = new(@"\A[A-Z]{2}[0-9]{2}[a-zA-Z0-9]{0,30}\z", RegexOptions.CultureInvariant);

    // replace($iban, '([\s])', ''): the whitespace XPath counts.
    private static readonly Regex XPathSpace = new(@"[ \t\n\r]", RegexOptions.CultureInvariant);

    /// <summary>BR-DE-19: the payment account identifier (BT-84) of a SEPA credit transfer (code 58) is a correct IBAN.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe19(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, SepaCreditTransfer)
            .Where(means => !IsIban(input.IsCii
                ? Path(means, Ram, "PayeePartyCreditorFinancialAccount", "IBANID").FirstOrDefault()?.Value
                : Path(means, Cac, "PayeeFinancialAccount").Elements(Cbc + "ID").FirstOrDefault()?.Value))
            .Select(_ => $"{PaymentInstructionsPath}.creditTransfers");
    }

    /// <summary>BR-DE-20: the debited account identifier (BT-91) of a SEPA direct debit (code 59) is a correct IBAN.</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe20(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, SepaDirectDebit)
            .Where(means => !IsIban(input.IsCii
                ? Path(means, Ram, "PayerPartyDebtorFinancialAccount", "IBANID").FirstOrDefault()?.Value
                : Path(means, Cac, "PaymentMandate", "PayerFinancialAccount").Elements(Cbc + "ID").FirstOrDefault()?.Value))
            .Select(_ => $"{PaymentInstructionsPath}.directDebit.debitedAccountIdentifier");
    }

    /// <summary>BR-DE-23-a: a credit transfer (code 30 or 58) carries the group of the credit transfer (BG-17).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe23A(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, CreditTransferCodes)
            .Where(means => means.Element(input.IsCii ? Ram + "PayeePartyCreditorFinancialAccount" : Cac + "PayeeFinancialAccount") is null)
            .Select(_ => $"{PaymentInstructionsPath}.creditTransfers");
    }

    /// <summary>BR-DE-23-b: a credit transfer (code 30 or 58) carries neither a payment card (BG-18) nor a direct debit (BG-19).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe23B(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, CreditTransferCodes)
            .Where(means => input.IsCii
                ? means.Element(Ram + "ApplicableTradeSettlementFinancialCard") is not null || HasCiiDirectDebit(input, means)
                : means.Element(Cac + "CardAccount") is not null || means.Element(Cac + "PaymentMandate") is not null)
            .Select(_ => PaymentInstructionsPath);
    }

    /// <summary>BR-DE-24-a: a card payment (code 48, 54 or 55) carries the payment card (BG-18).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe24A(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, CardPaymentCodes)
            .Where(means => means.Element(input.IsCii ? Ram + "ApplicableTradeSettlementFinancialCard" : Cac + "CardAccount") is null)
            .Select(_ => $"{PaymentInstructionsPath}.paymentCard");
    }

    /// <summary>BR-DE-24-b: a card payment (code 48, 54 or 55) carries neither a credit transfer (BG-17) nor a direct debit (BG-19).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe24B(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, CardPaymentCodes)
            .Where(means => input.IsCii
                ? means.Element(Ram + "PayeePartyCreditorFinancialAccount") is not null || HasCiiDirectDebit(input, means)
                : means.Element(Cac + "PayeeFinancialAccount") is not null || means.Element(Cac + "PaymentMandate") is not null)
            .Select(_ => PaymentInstructionsPath);
    }

    /// <summary>BR-DE-25-a: a SEPA direct debit (code 59) carries the direct debit (BG-19).</summary>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe25A(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return PaymentMeansOf(input, SepaDirectDebit)
            .Where(means => input.IsCii ? !HasCiiDirectDebit(input, means) : means.Element(Cac + "PaymentMandate") is null)
            .Select(_ => $"{PaymentInstructionsPath}.directDebit");
    }

    /// <summary>BR-DE-25-b: a SEPA direct debit (code 59) carries neither a credit transfer (BG-17) nor a payment card (BG-18).</summary>
    /// <remarks>CII also refuses the financial institutions of the payee and of the payer there.</remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe25B(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        XName[] refused = input.IsCii
            ? [Ram + "PayeePartyCreditorFinancialAccount", Ram + "PayeeSpecifiedCreditorFinancialInstitution", Ram + "PayerSpecifiedDebtorFinancialInstitution", Ram + "ApplicableTradeSettlementFinancialCard"]
            : [Cac + "PayeeFinancialAccount", Cac + "CardAccount"];

        return PaymentMeansOf(input, SepaDirectDebit)
            .Where(means => refused.Any(name => means.Element(name) is not null))
            .Select(_ => PaymentInstructionsPath);
    }

    /// <summary>BR-DE-30: a direct debit (BG-19) carries the bank assigned creditor identifier (BT-90).</summary>
    /// <remarks>
    /// UBL asks an invoice with a payment mandate for a party identifier of
    /// the scheme SEPA of the seller or the payee. CII takes the direct debit
    /// to be there when any of its three terms is, and then asks for the
    /// creditor identifier together with the mandate reference or the
    /// debited account, as the schematron tests it.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe30(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const string path = $"{PaymentInstructionsPath}.directDebit.bankAssignedCreditorIdentifier";
        if (input.IsCii)
        {
            var (mandate, creditor, account) = CiiDirectDebitTerms(input);

            return BrokenAt((mandate || creditor || account) && !((mandate || account) && creditor), path);
        }

        var parties = input.Root.Elements(Cac + "AccountingSupplierParty").Elements(Cac + "Party")
            .Concat(input.Root.Elements(Cac + "PayeeParty"));
        var hasCreditor = parties.Elements(Cac + "PartyIdentification").Elements(Cbc + "ID")
            .Any(identifier => identifier.Attribute(SchemeIdAttribute)?.Value == SepaScheme);

        return BrokenAt(UblMandates(input).Any() && !hasCreditor, path);
    }

    /// <summary>BR-DE-31: a direct debit (BG-19) carries the debited account identifier (BT-91).</summary>
    /// <remarks>
    /// UBL asks a payment mandate for a debited account. CII asks a direct
    /// debit for the debited account together with the mandate reference or
    /// the creditor identifier, as the schematron tests it.
    /// </remarks>
    /// <param name="input">The invoice.</param>
    public static IEnumerable<string> BrDe31(RuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        const string path = $"{PaymentInstructionsPath}.directDebit.debitedAccountIdentifier";
        if (input.IsCii)
        {
            var (mandate, creditor, account) = CiiDirectDebitTerms(input);

            return BrokenAt((mandate || creditor || account) && !((mandate || creditor) && account), path);
        }

        var mandates = UblMandates(input).ToList();

        return BrokenAt(mandates.Count > 0 && !mandates.Elements(Cac + "PayerFinancialAccount").Elements(Cbc + "ID").Any(), path);
    }

    /// <summary>Whether the value is a correct IBAN, as the schematron's <c>xr:checkIBAN</c> tests it.</summary>
    /// <remarks>
    /// The function of the schematron, not a validation of ISO 13616: the
    /// value without whitespace has the structure of
    /// <c>$XR-IBAN-REGEX</c>, and its letters, the country code moved to the
    /// end and upper-cased, become their code point less 55, its digits
    /// their value, and the number they spell leaves the remainder 1 by 97.
    /// A lower-case letter after the country code counts with its own code
    /// point, as it does there. No value is no IBAN.
    /// </remarks>
    /// <param name="value">The value, if there is one.</param>
    internal static bool IsIban(string? value)
    {
        var iban = NormalizeSpace(XPathSpace.Replace(value ?? string.Empty, string.Empty));
        if (!IbanStructure.IsMatch(iban))
        {
            return false;
        }

        const int letterOffset = 55;
        const int digitOffset = '0';
        var remainder = 0;
        foreach (var character in string.Concat(iban.AsSpan(4), iban[..2].ToUpperInvariant(), iban.AsSpan(2, 2)))
        {
            var number = character > '@' ? character - letterOffset : character - digitOffset;
            foreach (var digit in number.ToString(CultureInfo.InvariantCulture))
            {
                remainder = ((remainder * 10) + (digit - digitOffset)) % IbanModulus;
            }
        }

        return remainder == IbanRemainder;
    }

    /// <summary>The payment means of the document whose code, its whitespace normalised, is one of <paramref name="codes"/>.</summary>
    private static IEnumerable<XElement> PaymentMeansOf(RuleInput input, params string[] codes) => input.IsCii
        ? (HeaderSettlement(input)?.Elements(Ram + "SpecifiedTradeSettlementPaymentMeans") ?? [])
            .Where(means => codes.Contains(NormalizeSpace(means.Element(Ram + "TypeCode")?.Value), StringComparer.Ordinal))
        : input.Root.Elements(Cac + "PaymentMeans")
            .Where(means => codes.Contains(NormalizeSpace(means.Element(Cbc + "PaymentMeansCode")?.Value), StringComparer.Ordinal));

    /// <summary>The payment mandates of the UBL invoice's payment means.</summary>
    private static IEnumerable<XElement> UblMandates(RuleInput input) => input.Root.Elements(Cac + "PaymentMeans").Elements(Cac + "PaymentMandate");

    /// <summary>Whether a CII payment means carries a direct debit: a mandate reference or creditor identifier in the header, or a debited IBAN of its own.</summary>
    private static bool HasCiiDirectDebit(RuleInput input, XElement means)
    {
        var (mandate, creditor, _) = CiiDirectDebitTerms(input);

        return mandate || creditor || Path(means, Ram, "PayerPartyDebtorFinancialAccount", "IBANID").Any();
    }

    /// <summary>Which of the three terms of a CII direct debit the document carries: mandate reference (BT-89), creditor identifier (BT-90) and, in any payment means, debited account (BT-91).</summary>
    private static (bool Mandate, bool Creditor, bool Account) CiiDirectDebitTerms(RuleInput input)
    {
        var settlement = HeaderSettlement(input);

        return (
            Path(settlement, Ram, "SpecifiedTradePaymentTerms", "DirectDebitMandateID").Any(),
            Path(settlement, Ram, "CreditorReferenceID").Any(),
            Path(settlement, Ram, "SpecifiedTradeSettlementPaymentMeans", "PayerPartyDebtorFinancialAccount", "IBANID").Any());
    }
}
