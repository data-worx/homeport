# The e-invoicing module

The e-invoicing module, module id `e-invoicing`, takes the electronic
invoices you receive and tells you whether they are valid e-invoices under
EN 16931, and what they say. It covers the receiving side only: it does not
create, send or store an invoice. Each document is checked and answered in
the same request, and nothing of it is kept.

It understands an invoice as XML — UBL 2.1 invoice, UBL 2.1 credit note or
CII D16B — and the invoice a ZUGFeRD or Factur-X PDF carries. The syntax and
the rule set come from the document itself, from its root element and its
specification identifier (BT-24); you name neither.

## The endpoints

| Endpoint | Scope | Answers | Page |
|---|---|---|---|
| `POST /modules/e-invoicing/v1/validate` | `e-invoicing.validate` | The report: container, syntax, rule set, verdict and findings | [validating an invoice](validating-an-invoice.md) |
| `POST /modules/e-invoicing/v1/read` | `e-invoicing.read` | The same report, and the invoice in the semantic model of EN 16931 | [reading an invoice](reading-an-invoice.md) |

Both take the document as it is as the body, with `Content-Type`
`application/xml`, `text/xml` or `application/pdf`, up to 30 MB. Both count
one in the meter `documents` for every document they answer with `200`, and
nothing for a rejected one. Get a token with the scope as
[obtaining a token](obtaining-a-token.md) describes.

### Validate

```http
POST /modules/e-invoicing/v1/validate
Authorization: Bearer <token>
Content-Type: application/pdf

<the PDF>
```

```json
{
  "container": "pdf",
  "syntax": "cii",
  "customizationId": "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0",
  "ruleSet": "xrechnung",
  "ruleSetVersion": "3.0",
  "verdict": "invalid",
  "findings": [
    {
      "severity": "fatal",
      "rule": "BR-DE-15",
      "message": "The invoice carries no buyer reference (BT-10).",
      "location": null,
      "path": "$.buyerReference",
      "businessTerm": "BT-10"
    }
  ]
}
```

### Read

```http
POST /modules/e-invoicing/v1/read
Authorization: Bearer <token>
Content-Type: application/xml

<the XML invoice>
```

```json
{
  "report": {
    "container": "xml",
    "syntax": "ubl-invoice",
    "customizationId": "urn:cen.eu:en16931:2017",
    "ruleSet": "en16931",
    "ruleSetVersion": "2017",
    "verdict": "valid",
    "findings": []
  },
  "invoice": {
    "number": { "value": "INV-2026-0001", "schemeId": null, "schemeVersionId": null },
    "issueDate": "2026-11-02",
    "currencyCode": "EUR",
    "documentTotals": { "totalWithVat": "1190.00", "…": "…" },
    "…": "…"
  }
}
```

Every member of the report and of a finding is described under
[the report](validating-an-invoice.md#the-report) and
[findings](validating-an-invoice.md#findings), every field of the invoice
under [the fields](reading-an-invoice.md#the-fields).

## Rule sets

The specification identifier decides the rule set, compared exactly. The
ZUGFeRD / Factur-X profiles EN 16931 and XRECHNUNG carry the identifiers of
EN 16931 and XRechnung, so a PDF of either reports `en16931` or `xrechnung`.

| `ruleSet` | Version | Specification identifier (BT-24) | Valid from | Valid until |
|---|---|---|---|---|
| `en16931` | `2017` | `urn:cen.eu:en16931:2017` | — | — |
| `xrechnung` | `3.0` | `urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0` | 2023-08-01 | — |
| `xrechnung` | `2.3` | `urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_2.3` | 2023-08-01 | 2024-01-31 |
| `xrechnung-extension` | `3.0` | `urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#conformant#urn:xeinkauf.de:kosit:extension:xrechnung_3.0` | 2023-08-01 | — |
| `xrechnung-extension` | `2.3` | `urn:cen.eu:en16931:2017#compliant#urn:xoev-de:kosit:standard:xrechnung_2.3#conformant#urn:xoev-de:kosit:extension:xrechnung_2.3` | 2023-08-01 | 2024-01-31 |
| `xrechnung-cvd` | `0.9` | `urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0#compliant#urn:xeinkauf.de:kosit:xrechnung:cvd_0.9` | — | — |
| `factur-x-basic` | `1.0` | `urn:cen.eu:en16931:2017#compliant#urn:factur-x.eu:1p0:basic` | — | — |
| `factur-x-extended` | `1.0` | `urn:cen.eu:en16931:2017#conformant#urn:factur-x.eu:1p0:extended` | — | — |

The dates are issue dates (BT-2), not the day you send the document, and
are those [xeinkauf.de](https://xeinkauf.de/xrechnung/versionen-und-bundles/)
states; `—` means the source states no limit. An invoice issued outside its
version's window is still checked, with the warning `EINV-RULE-SET-WINDOW`.
The module keeps the current and the previous version of each line.

These documents are invoices, but no e-invoice under EN 16931, and get the
verdict `not-an-e-invoice`, with `200`:

| Document | Specification identifier |
|---|---|
| ZUGFeRD / Factur-X MINIMUM | `urn:factur-x.eu:1p0:minimum` |
| ZUGFeRD / Factur-X BASIC WL | `urn:factur-x.eu:1p0:basicwl` |
| ZUGFeRD 1.0 | root element `CrossIndustryDocument` in `urn:ferd:CrossIndustryDocument:invoice:1p0` |

An unknown identifier that starts with `urn:cen.eu:en16931:2017` is checked
against `en16931` alone, with the warning `EINV-RULE-SET-UNKNOWN`. Any other
identifier, or none, is answered with
[`unknown-rule-set`](../reference/modules/e-invoicing/problems/unknown-rule-set.md).

## What it checks

An invoice is checked in two stages: against the XML schema of its syntax,
and, when it fits, against the business rules of its rule set — the core,
calculation, decimal, code-list and VAT category rules of EN 16931, its
syntax rules for UBL and CII, and for XRechnung the rules of XRechnung. The
verdict and the findings match what the KoSIT validator reports for the
same document. Every rule is listed on the
[rules page](../reference/modules/e-invoicing/rules.md), and the versions of
the standards the rules come from on the
[standards page](../reference/modules/e-invoicing/standards.md).

Not checked: the PDF/A conformance of a PDF, the extension of XRechnung
Extension and ZUGFeRD EXTENDED beyond the core of EN 16931, and Peppol BIS.

## Rejected documents

A document the module cannot process at all is answered with `422` and one
of the module's
[problem types](validating-an-invoice.md#rejected-documents); a wrong
content type with `415`, a body over 30 MB with `413`. These count nothing.
