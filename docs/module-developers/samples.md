# Samples

A business module ships sample documents: inputs a person can send to try
the module by hand, without writing a document first or finding one whose
licence allows passing it on. They live with the module, in
`src/Modules/<Module>/samples/`, and a test holds them to what the module
answers, so they never drift from it. The e-invoicing module in
[`src/Modules/EInvoicing/samples/`](../../src/Modules/EInvoicing/samples/README.md)
is the reference.

## The directory

```text
src/Modules/<Module>/samples/
  README.md     every sample, what it shows, the answer to expect
  valid/        documents the module accepts, one per format it supports
  invalid/      documents it answers otherwise, one per way it can
```

`invalid/` holds every way the module answers a document other than
accepting it: a broken rule, a rejected document with its problem type, and
a document it accepts with a warning. The README says which is which.

## The README

`samples/README.md` has one table row per sample:

```markdown
| File | Shows | Status | Verdict | Findings or problem |
|---|---|---|---|---|
| `valid/xrechnung-3.0-invoice.ubl.xml` | XRechnung 3.0 invoice in UBL | 200 | valid | — |
| `invalid/unknown-syntax.xml` | A UBL order, no invoice syntax | 422 | — | unknown-syntax |
```

The columns after *Shows* are the module's answer, in the terms of its API.
A module whose answer has other parts names its own columns; the table is
what its test reads.

## The test

The module's API integration tests send every file under `valid/` and
`invalid/` to the module and compare the answer with the README row. A file
without a row fails, and so does a row without a file. For the e-invoicing
module that is `ValidationControllerSamplesTests` in
`Homeport.Modules.EInvoicing.Api.Tests.Integration`.

## Generated samples

A sample built from another, such as a hybrid PDF carrying an XML invoice,
is not edited by hand. A generator next to the samples writes it, a
file-based app run with `dotnet run --file`, and a test asserts that the
committed file equals what the generator builds. After changing the source
of such a sample, run the generator and commit both.

## What a sample may contain

A sample is written for Homeport: invented parties, amounts and
identifiers, no personal data, nothing copied from a source that may not be
redistributed — FeRD's sample PDFs, for example. A normative test suite a
module checks itself against, such as the KoSIT test suite, stays a test
fixture in `Homeport.Testing`, with its notice in `THIRD-PARTY-NOTICES.md`.
