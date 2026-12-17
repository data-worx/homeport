# Sample documents of the e-invoicing module

Documents to try the module by hand: e-invoices it accepts in every format it
supports, and documents it answers in each other way it can. They are written
for Homeport, describe a consulting invoice of 1,190.00 EUR from *Seller GmbH*
to *Buyer AG*, and are safe to share.

A test sends every file below to `POST /v1/validate` and asserts the row of
this table, so the table is what the module answers: the status, the verdict,
and the rules of the findings in the order the report lists them, or the
problem type of a rejected document. A file that is not listed fails the test.

## Valid

| File | Shows | Status | Verdict | Findings or problem |
|---|---|---|---|---|
| `valid/xrechnung-3.0-invoice.ubl.xml` | XRechnung 3.0 invoice in UBL | 200 | valid | — |
| `valid/xrechnung-3.0-credit-note.ubl.xml` | XRechnung 3.0 credit note in UBL | 200 | valid | — |
| `valid/xrechnung-3.0-invoice.cii.xml` | XRechnung 3.0 invoice in CII | 200 | valid | — |
| `valid/xrechnung-3.0-extension-invoice.ubl.xml` | XRechnung 3.0 with extension, invoice in UBL | 200 | valid | — |
| `valid/xrechnung-3.0-extension-credit-note.ubl.xml` | XRechnung 3.0 with extension, credit note in UBL | 200 | valid | — |
| `valid/xrechnung-3.0-extension-invoice.cii.xml` | XRechnung 3.0 with extension, invoice in CII | 200 | valid | — |
| `valid/en16931-invoice.ubl.xml` | Plain EN 16931 invoice in UBL | 200 | valid | — |
| `valid/en16931-invoice.cii.xml` | Plain EN 16931 invoice in CII | 200 | valid | — |
| `valid/factur-x-basic.cii.xml` | ZUGFeRD / Factur-X BASIC as XML, the invoice `factur-x-basic.pdf` carries | 200 | valid | — |
| `valid/factur-x-basic.pdf` | ZUGFeRD / Factur-X PDF in the profile BASIC | 200 | valid | — |
| `valid/factur-x-en16931.pdf` | ZUGFeRD / Factur-X PDF in the profile EN 16931, carrying `en16931-invoice.cii.xml` | 200 | valid | — |
| `valid/factur-x-xrechnung.pdf` | ZUGFeRD / Factur-X PDF in the profile XRECHNUNG, carrying `xrechnung-3.0-invoice.cii.xml` | 200 | valid | — |

## Invalid

| File | Shows | Status | Verdict | Findings or problem |
|---|---|---|---|---|
| `invalid/business-rule-broken.ubl.xml` | The amount due (BT-115) disagrees with the totals | 200 | invalid | BR-CO-16 |
| `invalid/missing-mandatory-element.ubl.xml` | No invoice number (BT-1), so the XML schema fails | 200 | invalid | EINV-SCHEMA |
| `invalid/zugferd-minimum.cii.xml` | ZUGFeRD MINIMUM, which is no e-invoice | 200 | not-an-e-invoice | — |
| `invalid/issue-date-outside-window.ubl.xml` | XRechnung 2.3, issued after its window closed; warnings only | 200 | valid | EINV-RULE-SET-WINDOW, BR-DE-21 |
| `invalid/xmp-profile-mismatch.pdf` | A PDF whose XMP metadata declares BASIC around an XRechnung invoice; a warning only | 200 | valid | EINV-XMP-PROFILE |
| `invalid/pdf-without-invoice.pdf` | A PDF that carries no invoice | 422 | — | pdf-without-invoice |
| `invalid/unreadable-document.xml` | XML with a document type declaration, which the module refuses to read | 422 | — | unreadable-document |
| `invalid/unknown-syntax.xml` | A UBL order, no invoice syntax | 422 | — | unknown-syntax |

A `200` counts one in the meter `documents`, a `422` nothing. The findings'
messages and the problem types are explained in
[validating an invoice](../../../../docs/api-consumers/validating-an-invoice.md).

## Sending a sample

With Homeport running and a token with the scope `e-invoicing.validate`, as
[validating an invoice](../../../../docs/api-consumers/validating-an-invoice.md#try-it-locally)
describes, from the repository root:

```bash
curl -s -X POST -H "Authorization: Bearer ${token}" \
  -H 'Content-Type: application/xml' \
  --data-binary @src/Modules/EInvoicing/samples/valid/xrechnung-3.0-invoice.ubl.xml \
  "${gateway}/modules/e-invoicing/v1/validate"
```

Send a PDF with `-H 'Content-Type: application/pdf'`. With the scope
`e-invoicing.read`, `/v1/read` answers the same report and the invoice it
read.

## Changing a sample

The PDFs are built from the XML they carry, as
`src/Tests/Homeport.Testing/EInvoicing/SamplePdfs.cs` lists them. After
changing such an XML, or that list, write them again and commit them:

```bash
dotnet run --file src/Modules/EInvoicing/samples/build-pdfs.cs
```

A test fails while a committed PDF differs from what the generator builds.
