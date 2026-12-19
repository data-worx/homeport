# Roadmap

Where homeport is going, in coarse phases. No dates, no estimates.
Each phase is broken into tickets when it is picked up — this file stays the
big picture, the tickets are the work.

Phases are ordered by dependency: a later phase assumes the earlier ones are
in place. Open questions live in GitHub Discussions.

## Stages

Homeport moves through three stages. Each is a set of criteria that can be
checked; a stage is reached when all of them hold.

- **Alpha**: the platform runs end to end, and every release documents and
  tests the upgrade from the one before. Breaking changes may come in any
  minor version, and the changelog names them.
- **Beta**: the module contract, the public APIs under `/v1` and the compose
  deployment are frozen in shape; a breaking change needs a deprecation in
  an earlier release. Homeport is feature-complete for 1.0 as this roadmap
  defines it.
- **1.0**: semantic versioning holds as a promise: no breaking change before
  2.0, security fixes as [SECURITY.md](SECURITY.md) states, and the upgrade
  from every 1.x tested.

Homeport is alpha since v0.3.0.

## M0 — Groundwork

Done.

The repository and the organisation around it, before the first line of
product code. Nothing of the product runs at the end of M0.

Done when:

1. The maintainer's setup is in place: `homeport.data-worx.de` resolves to
   GitHub Pages, `security@data-worx.de` receives mail, and the CLA workflow
   has its signatures token.
2. The Homeport design kit — tokens, icons, logos, illustrations and fonts —
   lives under `design/`.
3. The design kit's generated files are committed under `design/` and are
   rebuilt with `node design/tools/build-kit.mjs` after every change to a
   source.
4. `TRADEMARKS.md` states how the names "Homeport" and "data-worx" and their
   logos may be used.
5. `github.com/data-worx` shows an organisation profile with the data-worx
   branding.

Out of scope: any product code.

## M1 — v0.1 Walking skeleton

Done: released as v0.1.0.

One thin path that works end to end. No portal, no API keys, no real module.

Done when:

1. `docker compose up` (generated from the AppHost) starts gateway, registry,
   control plane, metering, Echo module, PostgreSQL, RabbitMQ, Valkey and
   Keycloak.
2. Echo registers with its manifest and sends heartbeats. Its route appears in
   the gateway without a restart. Stopping Echo removes the route after the
   TTL.
3. A seeded tenant and client exist (seed data and Keycloak realm import).
   `curl` with a client-credentials token reaches Echo.
4. Echo accepts only requests that carry a valid gateway-issued token
   ([ADR-0011](docs/architecture/adr/0011-gateway-issued-tokens-for-modules.md));
   a request without one is rejected with `401`.
5. Exceeding the plan's rate limit returns `429` with `Retry-After`, also with
   two gateway replicas.
6. Every call produces a `UsageRecorded` event that ends up aggregated in
   PostgreSQL. Duplicate events are not counted twice. The usage export works
   as CSV and JSON, for the calling tenant only.
7. One trace shows gateway → Echo → RabbitMQ → metering in the Aspire
   dashboard.
8. CI: build, tests, SBOM, Trivy scan of all images, cosign signing, push to
   GHCR on tag, nightly scan.
9. `LICENSE`, `SECURITY.md`, `CONTRIBUTING.md` (with the CLA) and a
   `README.md` with a quickstart.

Out of scope: portal, API keys, real modules, Helm chart, invoices, quotas,
the period-close webhook, an observability profile for the compose
deployment, a write API for the control plane, usage reporting from
asynchronous workers.

## M2 — v0.2 Admin portal

Done: released as v0.2.0.

The operator manages tenants, plans and clients in a web portal and reads
modules, usage and audit across tenants, without touching the database or
the seed data.

Done when:

1. The portal is for the operator only. The operator signs in with OIDC —
   authorization code with PKCE — at their own identity provider, and a
   configurable claim grants access. There is one role.
2. The portal is Blazor Server with MudBlazor, its theme generated from the
   design tokens. Its user interface is in English only.
3. The portal reaches the platform services only through an admin API on the
   gateway, on a separate port that the compose file does not publish.
4. Tenants can be listed, created and renamed.
5. Plans can be listed, created and changed, and deleted while no tenant
   uses them.
6. Clients are registered by a client id the identity provider already
   issued, with a tenant and a plan. A client's plan can be changed, and a
   client can be removed.
7. The registered modules can be read.
8. Usage can be read across tenants and exported.
9. Every admin change and every admin read of tenant data is audited in the
   same transaction, append-only, in the service that owns the data. The
   audit can be read in the portal.
10. TLS ends at the operator's reverse proxy. The portal trusts forwarded
    headers only from configured proxies and refuses to sign in over plain
    HTTP.
11. Upgrading from v0.1.0 is documented, and tested per schema: migrate to
    v0.1.0, seed, migrate to the latest version.
12. The portal image is scanned, listed in the third-party notices and signed
    like every own image.

Out of scope: tenant self-service, suspending or deleting a tenant, creating
clients at the identity provider, API keys, more than one role, active
invalidation of the gateway's cached client lookups, dashboards, localisation,
TLS between components
([discussion #4](https://github.com/data-worx/homeport/discussions/4)).

## M3 — v0.3 E-invoicing: receive

Done: released as v0.3.0.

The first business module: an operator validates and reads incoming
electronic invoices through the gateway.

Done when:

1. The module `e-invoicing` runs through the AppHost and the compose file.
2. `POST v1/validate` and `POST v1/read` take an XML document or a hybrid
   PDF and detect its format themselves.
3. XRechnung (UBL and CII, with Extension), ZUGFeRD / Factur-X in the
   profiles BASIC, EN 16931 and XRECHNUNG, and plain EN 16931 are validated
   and read.
4. The module is stateless and validates with its own validator, which agrees
   with the KoSIT validator on the KoSIT test suite.
5. Every processed document counts one `documents`.
6. The standards the module implements are watched by a scheduled workflow.

Out of scope: PDF/A conformance checks, full support of the ZUGFeRD profile
EXTENDED, Peppol BIS Billing 3.0, creating e-invoices, clearance countries
(FatturaPA, KSeF, CFDI) as a module of their own, asynchronous and batch
processing, a Peppol access point.

## M4 — v0.4 Operating tenants

The operator limits and allocates usage per tenant, and suspends or deletes
a tenant, without touching the database.

Done when:

1. A tenant has exactly one plan and a client none. The upgrade from v0.3.0
   gives each tenant the most generous plan of its clients.
2. A plan holds quotas per meter, per calendar day or month in UTC. Once a
   tenant's quota is used up, the gateway answers `429` with `Retry-After`
   and the problem type `quota-exceeded`, and the RateLimit headers show
   what is left of the quota of the route's meter.
3. When a day or a month closes, metering sends the operator's endpoint one
   signed webhook with the period's usage per tenant, module and meter, as
   an ADR on outgoing webhooks prescribes.
4. An operator suspends and resumes a tenant. The gateway answers a
   suspended tenant's requests with `403` and the problem type
   `tenant-suspended`.
5. An operator deletes a suspended tenant with its clients. Its usage and
   audit entries are kept.
6. Each of these is done through the admin API and the admin portal.

Out of scope: API keys, tenant self-service, active invalidation of the
gateway's cached client lookups, purging a deleted tenant's usage data,
webhook endpoints managed in the portal or per tenant, a helper in the SDK
for signing a module's webhooks.

## Later — not yet phased

- API keys
- Tenant self-service
- Active invalidation of the gateway's cached client lookups
- Purging a deleted tenant's usage data
- Webhook endpoints managed in the portal or per tenant
- A helper in the SDK for signing a module's webhooks
- Helm chart
- Usage reporting from asynchronous workers
- Observability profile for the compose deployment: Grafana with a Homeport
  dashboard
- `Deprecation` and `Sunset` headers for module routes
- Operator-defined module groups under `/modules/`
- In-product developer portal: a catalogue of the modules registered in an
  installation, built from their manifests and OpenAPI documents
- Typed .NET client in `Homeport.Shared.Client`: calls the platform and
  catalog module APIs and obtains tokens with client credentials
  ([ADR-0018](docs/architecture/adr/0018-where-wire-types-live.md))
- PDF/A conformance checks of hybrid e-invoices
- Full support of the ZUGFeRD profile EXTENDED
- Peppol BIS Billing 3.0
- Creating e-invoices
- Clearance countries (FatturaPA, KSeF, CFDI) as a module of their own
- Asynchronous and batch processing of e-invoices
- A Peppol access point
