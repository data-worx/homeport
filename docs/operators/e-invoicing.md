# The e-invoicing module

The e-invoicing module validates and reads the electronic invoices your
tenants receive; what it answers is described in
[the e-invoicing module](../api-consumers/e-invoicing.md) for API consumers.
It runs as the image `ghcr.io/data-worx/homeport-module-e-invoicing`, as the
service `e-invoicing` of the compose file, and is reached only through the
gateway, under `/modules/e-invoicing/`.

## It stores nothing

The module keeps no state. It checks each document in the request that
brings it and forgets it with the answer:

- It has no database schema, no `migrate` step, and needs neither the
  broker nor Valkey.
- It writes no document, no part of one and no finding to disk or into its
  log.
- Its rules, schemas, code lists and the catalog of rule sets are embedded
  in the image and versioned with it. An operator cannot override them; a
  newer version of a standard comes with a newer release of Homeport. The
  versions in a release are listed on the module's
  [standards page](../reference/modules/e-invoicing/standards.md).

So the module needs no backup, and any number of instances run side by
side; each registers on its own.

## What it needs

| What | Why | See |
|---|---|---|
| The registry, with a registration key for `e-invoicing` | Its instances register their routes there | [the registry](registry.md#registration-keys) |
| The gateway | It validates the gateway's module tokens against the gateway's JWKS | [module token](../module-developers/module-token.md) |
| The scopes `e-invoicing.validate` and `e-invoicing.read` at your identity provider | A client gets a token for `validate` or `read` only with its scope | [identity provider](identity-provider.md) |

The module calls no service outside your installation: it needs no internet
access, and no validator, code list or schema is fetched at run time.

## Configuration

The module has no settings of its own. It takes those every module built on
`Homeport.Sdk` takes:

| Environment variable | Compose `.env` | Meaning |
|---|---|---|
| `Homeport__Registry__Url` | — | The registry, `http://registry` in the compose file |
| `Homeport__Registry__Key` | `E_INVOICING_REGISTRATION_KEY` | The module's registration key, a secret; the same value the registry has for `e-invoicing` |
| `Homeport__Registry__InstanceAddress` | `E_INVOICING_PORT` | Where the gateway reaches this instance, `http://e-invoicing:${E_INVOICING_PORT}` in the compose file |
| `OTEL_SERVICE_NAME` | — | `homeport-module-e-invoicing` |

A request body may be up to 30 MB, the default of the web server; a larger
one is answered with `413`. A reverse proxy in front of the gateway that
allows less refuses large PDFs before they reach Homeport.

## Usage

Every document the module answers with `200` counts one in the meter
`documents` of the calling tenant, a rejected one nothing. A plan limits the
requests of a tenant as for every module
([throttling](throttling.md)); the usage is read and exported as
[metering](metering.md) describes.

## Health, logs and traces

The module answers `/health/live` and `/health/ready` like every service.
It logs its registration as every module does and the defaults of
`Homeport.Shared.ServiceDefaults` ([logging](logging.md)); it logs nothing
per document. Its spans carry the service name `homeport-module-e-invoicing`
and belong to the trace of the request ([tracing](tracing.md)).
