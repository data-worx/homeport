# Changelog

All notable changes to this project are documented here.

The format is based on [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- Homeport's release stages — alpha, beta and 1.0 — are defined, each by
  criteria that can be checked, in [the roadmap](ROADMAP.md#stages).
  Homeport is alpha since v0.3.0: breaking changes may still come in any
  minor version, and the changelog names them.
- The gateway and metering run on Wolverine 7. Metering's message handler
  is generated ahead of time instead of compiled when the service starts,
  so the images no longer carry the Roslyn compiler, and Wolverine's own
  metrics now reach the OTLP endpoint under the meter `Wolverine`.

### Security

- The compose file pins a rebuilt Valkey 9.2 image, whose busybox no longer
  carries CVE-2026-124747.

## [0.3.0] - 2026-12-17

### Added

- Sample documents for the e-invoicing module in
  `src/Modules/EInvoicing/samples/`: a valid e-invoice in every format the
  module supports — XRechnung 3.0 with and without extension in UBL and CII,
  plain EN 16931, ZUGFeRD / Factur-X PDFs in BASIC, EN 16931 and XRECHNUNG —
  and a document for each way it answers otherwise, each listed with the
  answer to expect, so the module can be tried by hand without writing an
  invoice first.
- A module can report that a request counts nothing, with
  `X-Homeport-Usage: <meter>=0` or `ReportUsage(meter, 0)` in the SDK, so a
  request it rejects no longer counts the route's quantity. The usage event
  is still recorded, with quantity `0`. Echo counts an empty batch as no
  item. See [reporting usage](docs/module-developers/reporting-usage.md).
- The e-invoicing module, the first business module, runs in the AppHost and
  the compose file as the image `homeport-module-e-invoicing`.
  `POST /modules/e-invoicing/v1/validate` takes a received invoice as XML or
  as a ZUGFeRD / Factur-X PDF and reports its container, its syntax — UBL
  invoice, UBL credit note or CII — and the rule set and version its
  specification identifier claims: EN 16931, XRechnung 3.0 and 2.3 with and
  without extension, Factur-X BASIC and EXTENDED. ZUGFeRD MINIMUM, BASIC WL
  and 1.0 get the verdict `not-an-e-invoice`. An issue date outside the
  claimed version's window and a PDF whose XMP profile disagrees with its
  invoice are reported as warnings. It refuses a document type declaration,
  a PDF without an embedded invoice and an invoice of an unknown rule set.
  Every processed document counts one in the meter `documents`, a rejected
  one nothing. See
  [validating an invoice](docs/api-consumers/validating-an-invoice.md).
- `POST /modules/e-invoicing/v1/read`, with the scope `e-invoicing.read`,
  reads a received invoice into the semantic model of EN 16931 and returns
  it with the report `validate` gives. The model is the same for UBL and CII
  and has a field for every business term; amounts, quantities and prices
  come back as the document writes them, dates as `yyyy-MM-dd`, attachments
  as metadata without their content. An invalid invoice is still read as far
  as it goes. The extension of XRechnung Extension and ZUGFeRD EXTENDED is
  left out, with a warning. The local Keycloak realm offers the new scope;
  an operator creates it at their identity provider. See
  [reading an invoice](docs/api-consumers/reading-an-invoice.md).
- The e-invoicing module validates an invoice against the XML schema of its
  syntax, UBL 2.1 or CII D16B, as the first stage of validation. The report
  of `validate` and `read` now gives the verdict `valid` or `invalid` for
  every e-invoice, and each schema violation as a `fatal` finding with the
  rule `EINV-SCHEMA`, a message that names what is missing or out of place,
  and its location in the document as an XPath. A finding also carries
  `path` and `businessTerm`, set once the business rules arrive. See
  [validating an invoice](docs/api-consumers/validating-an-invoice.md#findings).
- The e-invoicing module checks an invoice that fits its XML schema against
  the 58 core rules of EN 16931, BR-01 to BR-65, as the second stage of
  validation, under every rule set it knows. A broken rule is a finding with
  the official rule identifier, a message of the module's own, the business
  term it concerns and its `path` in the invoice `read` returns; it reports
  what the KoSIT validator reports for UBL and CII alike. The rules are
  listed on the module's
  [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module also checks the 23 calculation rules (BR-CO) and
  the 21 decimal rules (BR-DEC) of EN 16931: the document totals, the VAT
  breakdown and the VAT amounts must add up as the standard computes them,
  a seller must be identified, a VAT identifier must start with a country
  prefix, and an amount may carry at most two decimals. Four BR-CO rules no
  machine can check are listed and never reported. See the
  [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module also checks the 23 code-list rules (BR-CL) of
  EN 16931: every code, currency, country, unit, scheme and media type must
  come from its code list, as the EN 16931 validation artefacts 1.3.17 list
  them. Under XRechnung an unknown unit or item identifier scheme is a
  warning, and under XRechnung with extension the schemes and media types
  the extension allows are information, as the KoSIT validator weighs them.
  See the [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module also checks the 98 VAT category rules of EN 16931,
  BR-S, BR-Z, BR-E, BR-AE, BR-IC, BR-IG, BR-IP, BR-G, BR-O and BR-B: a
  category used on a line, an allowance or a charge needs its VAT
  breakdown, the rate and the tax amount the category demands, the tax
  identifiers of seller and buyer it requires, and an exemption reason
  where it is exempt. As in the EN 16931 validation artefacts 1.3.17, CII
  reports the rules of IGIC (L) as BR-IP and those of IPSI (M) as BR-IG,
  the other way round from UBL; the message of a finding names the category
  it checked. See the [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module knows XRechnung CVD 0.9, the XRechnung variant for
  the reporting of the Clean Vehicles Directive, and reports it as the rule
  set `xrechnung-cvd` instead of checking it against EN 16931 alone with a
  warning. As in the KoSIT validator, an item classification scheme outside
  UNTDID 7143, such as the scheme `CVD` for vehicle categories, is
  information, and an unknown unit or item identifier scheme a warning. See
  [validating an invoice](docs/api-consumers/validating-an-invoice.md#rule-sets).
- The e-invoicing module also checks the 61 rules of XRechnung, as the
  XRechnung schematron 2.6.0 tests them: an XRechnung needs payment
  instructions, a buyer reference, a seller contact with telephone and email,
  cities and post codes, and correctly written cash discount terms; a SEPA
  payment should carry a correct IBAN. XRechnung Extension adds its rules on
  sub invoice lines, third party payments and the schemes XR01 to XR03, and
  XRechnung CVD its rules on contract and tender references, vehicle
  categories and the clean vehicle attribute. See the
  [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module also checks the 758 syntax rules of EN 16931 for
  UBL (UBL-CR, UBL-SR, UBL-DT): an element or attribute of UBL that
  EN 16931 does not use is reported, mostly as a warning, and an element
  that EN 16931 allows once must not repeat. XRechnung refuses sub invoice
  lines (UBL-CR-646) as an error, as the KoSIT validator does, and
  XRechnung Extension accepts them and third party payments as information.
  See the [rules page](docs/reference/modules/e-invoicing/rules.md).
- The e-invoicing module also checks the 587 syntax rules of EN 16931 for
  CII (CII-SR, CII-DT): an element or attribute of CII that EN 16931 does
  not use is reported, as a warning or an error as the rule weighs it, and
  an element that EN 16931 allows once must not repeat. Under XRechnung,
  repeated payment terms, a line without exactly one VAT category and a
  contact with both a person and a department name are errors, as the
  KoSIT validator weighs them. See the
  [rules page](docs/reference/modules/e-invoicing/rules.md).

### Changed

- The module contract is at version 2. The registry accepts modules of
  version 1 and 2, so a module built on an older SDK keeps registering.

- The compose file runs RabbitMQ 4.4 instead of 4.3.
- The compose file runs Valkey 9.2 instead of 9.1.

### Fixed

- The compose file keeps the data of PostgreSQL, RabbitMQ and Valkey in the
  named volumes `postgres-data`, `rabbitmq-data` and `valkey-data`.
  `docker compose down` no longer loses the database; a recreated broker
  keeps its durable queues, undelivered usage and the dead-letter queue
  under the fixed node name `rabbit@localhost`; and Valkey saves its
  rate-limit and quota counters to disk. An existing installation moves its
  database onto the new volume as [upgrading](docs/operators/upgrading.md)
  describes, which also says to enable RabbitMQ's feature flags after an
  upgrade of the broker.
- The compose file keeps the portal's data protection keys in the named
  volume `portal-data`, so a recreated portal container no longer signs every
  operator out. Include the volume in your backup; see
  [the admin portal](docs/operators/admin-portal.md#sessions).

### Security

- The images run on .NET 10.0.16, which fixes the denial-of-service
  vulnerabilities CVE-2026-128145 and CVE-2026-136568. The shipped
  `Microsoft.Bcl.Cryptography` moves from 10.0.2 to the fixed 10.0.16, and
  JwtBearer, OpenIdConnect and OpenApi to 10.0.16.

## [0.2.0] - 2026-11-18

### Added

- Upgrading from v0.1.0 is documented step by step: the backup, the new
  database role `metering_admin`, the portal's settings, the new compose
  file, migrating, and the way back if a step fails. Every release from now
  on is tested as an upgrade from the one before: the data the previous
  release wrote survives the new migrations unchanged. See
  [upgrading](docs/operators/upgrading.md).

- The operator reads the audit log in the admin portal: who changed which
  tenant, plan or client and who read which tenant's usage, from the
  control plane and metering in one list, newest first, filterable by
  period, operator and target, page by page. When one service does not
  answer, the page shows the others' entries and names the missing one.
  The admin API serves each log at `GET /platform/v1/admin/control-plane/audit`
  and `GET /platform/v1/admin/metering/audit`; reading it writes no entry.
  See [the admin portal](docs/operators/admin-portal.md#audit-log) and
  [the admin API](docs/operators/admin-api.md#audit).

- The operator reads the usage of every tenant in the admin portal: one row
  per tenant and one column per module and meter, summed over a period and
  filterable by tenant, module and meter, with totals, and downloads it per
  hour or day as CSV or JSON. The admin API serves it at
  `GET /platform/v1/admin/usage`, from metering, which reads it as the new
  database role `metering_admin` and records every read in
  `metering.audit_entries`. An existing installation creates the role by
  hand before it migrates; metering reports unhealthy while the role
  cannot sign in. See
  [the admin portal](docs/operators/admin-portal.md#usage) and
  [metering](docs/operators/metering.md#preparing-the-database).

- The operator sees the registered modules in the admin portal: each
  module with its versions, contract versions, instances, last heartbeat,
  routes and a link to its API docs where they are served, and per module
  its instances and its routes with the version whose declaration applies.
  The admin API serves them at `GET /platform/v1/admin/modules`, from the
  registry. See [the admin portal](docs/operators/admin-portal.md#modules).

- The operator registers clients in the admin portal: a list with the
  tenant and plan of each client, filterable by tenant, a dialog to register
  a client id of the identity provider for a tenant and a plan, changing a
  client's plan, and remove with a confirmation. Homeport never creates
  clients at the identity provider. A client keeps its tenant. See
  [the admin portal](docs/operators/admin-portal.md#clients).

- The admin API serves `GET`, `POST`, `PUT` and `DELETE` under
  `/platform/v1/admin/clients`, each change with its audit entry. See
  [the admin API](docs/operators/admin-api.md#endpoints).

- The identity provider page shows how to set up Keycloak as the production
  identity provider: the clients of the tenants and the portal's sign-in.
  See [Keycloak as your identity provider](docs/operators/identity-provider.md#keycloak-as-your-identity-provider).

- The operator manages plans in the admin portal: a list with the rate
  limit and the number of clients of each plan, dialogs to create and
  change one, and delete with a confirmation. A plan's name is unique,
  compared case-sensitively, and its requests per second and burst are
  positive. A changed plan takes effect at the gateway within
  `ControlPlane:ClientCacheLifetime`, one minute by default. See
  [the admin portal](docs/operators/admin-portal.md#plans).

- The admin API serves `GET`, `POST`, `PUT` and `DELETE` under
  `/platform/v1/admin/plans`, each change with its audit entry. A plan that
  a client uses is not deleted; the answer is `409` with the new problem
  type [`plan-in-use`](docs/reference/problems/plan-in-use.md). See
  [the admin API](docs/operators/admin-api.md#endpoints).

- The operator manages tenants in the admin portal: a list with search, and
  dialogs to create and rename a tenant. A tenant's name is unique,
  compared case-sensitively. The pages show every problem of the admin API
  the same way, with the reason at the form field it belongs to and the
  trace id. See [the admin portal](docs/operators/admin-portal.md#tenants).

- The admin API serves `GET`, `POST` and `PUT` under
  `/platform/v1/admin/tenants`. Every change writes an entry with the
  operator's subject and display name into `control_plane.audit_entries`,
  which the control plane can add to but never change or delete. See
  [the admin API](docs/operators/admin-api.md#endpoints).

- The admin portal, the new image `homeport-portal`: the operator signs in
  at their own identity provider with authorization code and PKCE, and needs
  a configurable claim, such as `roles` with `homeport-admin`, to get in.
  The portal signs in over HTTPS only, behind a reverse proxy whose
  forwarded headers it trusts, and its error pages show the trace id. So far
  it is the shell its pages for tenants, plans, clients, modules, usage and
  the audit log will follow in. See [the admin portal](docs/operators/admin-portal.md).

- The gateway serves the admin API under `/platform/v1/admin/...` on a port
  of its own, for the operator's tokens from the identity provider that
  carry a configurable admin claim, and forwards each request to the
  platform service with a caller token of scope `admin`. On the public port
  the admin API does not exist, and the compose file does not publish the
  admin port. The admin endpoints of the services follow with the admin
  portal. See [the admin API](docs/operators/admin-api.md).

### Changed

- The compose file runs one gateway on a fixed host port,
  `GATEWAY_HOST_PORT` in `.env` (`5100` from `create-env.sh`), instead of
  two replicas on ports Docker picked on every start, so a reverse proxy
  or load balancer has a stable address to point at. An existing `.env`
  adds the variable. More replicas run from an override file; see
  [running behind a reverse proxy](docs/operators/reverse-proxy.md#scaling-out-the-gateway).

### Fixed

- When the gateway cannot forward a platform or admin request, such as
  `GET /platform/v1/usage`, because the platform service behind it cannot
  be reached, has no instance available or does not answer in time, it
  answers with the new problem types `platform-service-unreachable` (502),
  `platform-service-unavailable` (503) and `platform-service-timeout` (504).
  Before, it answered with the `module-*` types, which named a module
  where none was involved. Module routes keep their types. See
  [problem types](docs/reference/problems/README.md).

- The gateway gives up on a forwarded request after 30 seconds without
  activity, set by `Gateway:Forwarding:Timeout`, and answers `504` with a
  timeout problem, on module, platform and admin routes alike.
  Before, it waited up to 100 seconds for a service that had stopped
  answering, long after the caller had given up. See
  [running behind a reverse proxy](docs/operators/reverse-proxy.md#timeouts).

### Security

- PostgreSQL runs on `postgres:18.7-alpine`, which carries the fixed
  krb5-libs 1.22.3-r0 and libxslt 1.1.43-r4. The 19 findings in them that
  were accepted until 2026-11-30 are gone from the image and no longer
  ignored by the scan.

- The registry refuses a module id that starts with `homeport-`, in a
  manifest and in its configured registration keys, and a registration key
  for the reserved id `platform`. Such an id named the
  audience of a platform service, so the module's tokens were valid there.
  See [the module contract](docs/reference/module-contract/README.md).

- The control plane's client lookup answers only the gateway's service
  token. A caller token for the control plane, the operator's for the admin
  API included, was let through and is now answered with `403`
  `insufficient-scope`. See [the control plane](docs/operators/control-plane.md#the-service).

- The registry's route table answers only the gateway's service token. Any
  other token of the gateway for the registry, a caller token included, is
  answered with `403` `insufficient-scope`. See
  [the registry](docs/operators/registry.md#reading-the-routes).

## [0.1.0] - 2026-11-11

### Added

- A request to a module is one trace from the gateway through the module and
  RabbitMQ to metering, with the client's `traceparent` honoured throughout.
  Every span of it carries the tenant, client and module
  (`homeport.tenant.id`, `homeport.client.id`, `homeport.module.id`) and,
  where it applies, the meter (`homeport.meter`). The new metric
  `homeport.gateway.requests` counts requests per module and status code. See
  [tracing](docs/operators/tracing.md).

- The platform document of the API docs at `/platform/docs` lists the
  platform APIs, starting with the usage export at `GET /platform/v1/usage`,
  with the parameters and responses the service behind each describes.
  Metering serves its OpenAPI document to the gateway; the gateway reads it
  every 30 seconds and keeps the last one while metering is unavailable. See
  [API docs](docs/api-consumers/api-docs.md).

- A tenant reads its own usage at `GET /platform/v1/usage`, per hour or per
  day and optionally per module and meter, as JSON or, with
  `Accept: text/csv`, as CSV with a header row, for showback and
  chargeback. The client needs the scope `usage.read`; the gateway forwards
  the call to metering with a token that names the client's tenant, and
  metering serves that tenant's rows only. The call is rate-limited but not
  metered. See [reading usage](docs/api-consumers/reading-usage.md).

- Homeport starts locally with its infrastructure — PostgreSQL, RabbitMQ,
  Valkey and Keycloak — either through the .NET Aspire AppHost or through a
  Docker Compose file generated from it. Every third-party image is pinned by
  digest. See [running Homeport locally](docs/operators/running-locally.md).
- The module SDK, `Homeport.Sdk`, and the Echo reference module built on it.
  A module declares its manifest in code; the SDK serves it with the health
  endpoints and an OpenAPI document. Echo returns whatever it is sent and runs in the AppHost and the
  compose file. See [declaring a manifest](docs/module-developers/declaring-a-manifest.md).
- The gateway, Homeport's single entry point. A request to
  `/modules/echo/v1/echo` reaches the Echo module as `/v1/echo`; incoming
  `X-Homeport-*` headers are removed and `traceparent` is passed on, so a
  caller can neither impersonate the platform nor lose its trace. The gateway is
  the only service with an external endpoint; modules stay on the internal
  network. Echo gains `GET /v1/request`, which shows the headers it received.
  See [calling a module](docs/api-consumers/calling-a-module.md).
- The gateway signs tokens. It loads an ES256 signing key from its
  configuration, refuses to start without one, and publishes the public keys
  at `/.well-known/jwks.json`. A second public key can be published next to
  it, so the key rotates without rejecting a single request. The gateway can
  issue short-lived service tokens for its calls to platform services, and a
  shared building block lets a service accept those tokens and nothing else.
  The AppHost generates a key for local runs; the compose file takes it from
  `.env`. See [the gateway's signing key](docs/operators/signing-key.md).
- Modules built with the SDK answer every error as Problem Details
  (`application/problem+json`) with a `traceId`, so a caller handles one
  error format. An unhandled exception becomes a `500` that reveals nothing
  of its cause, and an invalid request a `400` that lists each failure by its
  camelCase field path. A module declares its own problem types and maps
  business errors onto them. Echo answers a request without a body with a
  problem type of its own. See [answering errors](docs/module-developers/answering-errors.md)
  and [problem types](docs/reference/problems/README.md).
- The gateway holds every error response to Problem Details, whichever
  module answered. A module's Problem Details 4xx passes through with the
  gateway's `traceId`; any other error body, and the body of every 5xx, is
  replaced, so no module internals reach the caller. The gateway's own errors
  carry types of their own — `unknown-module`, `module-unreachable`,
  `module-unavailable`, `module-timeout` — so a caller can tell them from a
  module's. See [errors](docs/api-consumers/errors.md).
- A module's OpenAPI document describes its endpoints from the XML docs of
  its controllers, names every operation, and lists the errors every module
  endpoint can answer with — `401`, `403`, `429` and `500` — as Problem
  Details. `ModuleOpenApi.Validate` lets a module's test fail on an operation
  without a summary, an operation id or a success response. A module now
  calls `AddOpenApi` itself. See [documenting endpoints](docs/module-developers/documenting-endpoints.md).
- `Homeport.Shared.Client` holds the wire types Homeport ships: the module
  manifest, `ProblemResponse` to read any Homeport error, and the request and
  response types of the catalog modules, starting with Echo. It references
  nothing, so a .NET caller takes the types without taking ASP.NET or the
  SDK, and it is published with the SDK under the same version.
  `ModuleManifest` and `ManifestRoute` moved there from `Homeport.Sdk`. See
  [calling a module](docs/api-consumers/calling-a-module.md) and
  [errors](docs/api-consumers/errors.md).
- The gateway, the SDK and the token validation of the platform services
  log what an operator needs to diagnose them: each service logs its start
  with its effective configuration, never a key; a rejected gateway token and
  a failed retrieval of the gateway's JWKS are warnings. The level is set per
  category through environment variables. See [logging](docs/operators/logging.md).
- Modules register themselves, and the gateway routes to them live. The new
  registry keeps every running module instance for 30 s after its last
  heartbeat, in Valkey; a module built with the SDK registers once it has
  started and sends a heartbeat every 10 s. The gateway reads the routes from
  the registry every 5 s, so starting a module makes it reachable and stopping
  it removes its routes, with no configuration change at the gateway. Each
  route goes only to the instances that declare it, which allows rolling
  updates and two major versions side by side; while the registry is down,
  the gateway keeps the last known routes. A module authenticates with a
  registration key per module id, of which two can be valid at once for a
  rotation without downtime; the registry checks the manifest and refuses a
  broken one with `422` `invalid-manifest`, and the SDK logs why and stops.
  The gateway now forwards only the routes a module declares. See
  [the registry](docs/operators/registry.md) and
  [registering a module](docs/module-developers/registering-a-module.md).
- The control plane knows the installation's tenants, their plans and their
  clients, and tells the gateway which tenant and plan a client belongs to,
  at `GET /clients/{clientId}` behind a gateway service token. In this
  release it holds one tenant, plan and client, seeded from configuration.
  Homeport's database is prepared by an init script that gives each service
  its own schema, an owner role for its migrations and an app role without
  DDL rights to run as; a one-shot `migrate` step applies the migrations and
  the seed, and the control plane starts only after it succeeded. See
  [the control plane](docs/operators/control-plane.md) and
  [the data model](docs/architecture/data-model.md).
- The gateway authenticates the clients that call modules. A client gets a
  token from the operator's identity provider with the client-credentials
  grant; the gateway validates it against the configured authority and
  audience, reads the client id from a configurable claim (`azp` by default)
  and asks the control plane which tenant the client belongs to, keeping the
  answer for a configurable time. No or an invalid token is answered with
  `401` `unauthorized`, a client the control plane does not know with `403`
  `unknown-client`, and an unreachable control plane with `503`
  `control-plane-unavailable`. Module routes are no longer anonymous. For
  development, Keycloak imports the realm `homeport` with the client the
  control plane seeds, its secret generated rather than committed, and is
  reachable from the host at `localhost:8080`. See
  [obtaining a token](docs/api-consumers/obtaining-a-token.md) and
  [connecting an identity provider](docs/operators/identity-provider.md).
- Modules trust the gateway's token and nothing else. For every request it
  forwards, the gateway replaces the client's token with a short-lived token
  of its own — audience the module id, claims tenant, client, subject and
  scopes, 60 s by default — so the client's credential never reaches a module
  and reaching the internal network no longer lets anyone act as a tenant.
  The gateway also checks the scope each route declares in the manifest and
  answers a token without it with `403` `insufficient-scope`. Modules built
  with the SDK reject every request without a valid module token with `401`,
  get a policy per scope of the manifest and read the caller with
  `HomeportCaller`. Echo now requires `echo.invoke` and gains `GET /v1/caller`;
  the local Keycloak client gets `echo.invoke` only when the token request
  asks for it. See [the module token](docs/module-developers/module-token.md)
  and [connecting an identity provider](docs/operators/identity-provider.md).
- Homeport meters usage. Every request the gateway forwards to a module
  becomes a usage event — tenant, client, module, the route template, its
  meter and quantity, status, duration and trace id — which the new metering
  service adds to an hourly and a daily aggregate per tenant, module and
  meter, in UTC. An event delivered twice counts once. Events and aggregates
  are the first tenant-owned data, kept apart per tenant by query filters
  and PostgreSQL row-level security. Without an outbox, an event can be lost
  between the gateway and RabbitMQ: one the broker does not take within the
  gateway's retries is counted in `homeport.gateway.usage.dropped`. Raw
  events have no retention yet. The gateway and metering connect to
  RabbitMQ with a user of their own each, which the broker's new init script
  creates; the database init script and the compose `.env` gain metering's
  passwords. See [metering](docs/operators/metering.md) and
  [how metering works](docs/architecture/metering.md).
- A module can report how much a request counts with the response header
  `X-Homeport-Usage: <meter>=<quantity>`, so a batch or a large document is
  not metered like a single call. The gateway removes the header before the
  caller sees it. A report in a meter the route does not declare, or with a
  quantity that is not a positive integer, falls back to the route's
  quantity, is logged at Warning and counted in
  `homeport.gateway.usage.rejected`. `Homeport.Sdk` reports with
  `Response.ReportUsage(meter, quantity)`. Echo gains
  `POST /v1/echo/batch`, which counts one in the meter `items` per item. See
  [reporting usage](docs/module-developers/reporting-usage.md).
- Every API of an installation in one place: the gateway serves Scalar at
  `/platform/docs`, with one document per module and one for the platform.
  A module's document shows the paths a caller actually uses and only the
  routes the gateway forwards, each as the newest instance describes it.
  Requests are tried with a pasted bearer token. Everything is served by the
  gateway; nothing is loaded from or sent to a CDN. On by default only in
  Development, where the Aspire dashboard links it as `API docs` on the
  gateway; `Gateway:Docs:Enabled` switches it on elsewhere, anonymously.
  See [API docs](docs/api-consumers/api-docs.md) and
  [switching them on](docs/operators/api-docs.md).
- The gateway holds every tenant to the rate limit of its plan, a token
  bucket of the plan's burst refilled at its requests per second. A request
  over it is answered with `429`, `Retry-After` and the problem type
  `rate-limited`, never reaches the module and is not metered; every module
  response carries the `RateLimit-Policy` and `RateLimit` headers. The
  buckets live in Valkey, so the limit holds across gateway replicas, and the
  AppHost and the compose file now run two. While Valkey is down the gateway
  fails open and counts the requests it let through. See
  [rate limits](docs/api-consumers/rate-limits.md) and
  [throttling](docs/operators/throttling.md).
- Releases with signed images. A tag publishes Homeport's own images to
  GHCR as `ghcr.io/data-worx/homeport-<component>`, each signed with cosign
  and carrying its SBOM as a signed attestation. An operator verifies an
  image with `cosign.pub` from the repository alone, without network access
  to Sigstore. Each GitHub release carries a compose file pinned to the
  released images by digest, the `deploy/` directory it needs, and the SBOM
  of every image. A release is refused without its section in this
  changelog. See [verifying an image](docs/operators/verifying-images.md).

### Changed

- The module contract is normative at `contractVersion` 1. `Homeport.Sdk`
  and Echo declare 1, and the registry accepts only 1, so a module built on
  a draft of the contract is rejected with `422` until it is rebuilt.
- Homeport's own images are named after their component — `homeport-gateway`,
  `homeport-registry`, `homeport-control-plane`, `homeport-metering`,
  `homeport-module-echo` — locally as in GHCR. A `.env` for the compose file
  that names the old local images needs the new names.
- The registry rejects a manifest whose `openApiUrl` is not an absolute path
  on the instance, such as `/openapi/v1.json`, with `422`. A module built
  with `Homeport.Sdk` already sends one.

### Fixed

- Keycloak in the AppHost serves plain HTTP on `localhost:8080` even where
  the ASP.NET Core development certificate is trusted. Before, a trusted
  certificate moved Keycloak to HTTPS, so no client got a token and every
  call through the gateway was answered with `401`.
- The control plane and metering answer on `localhost:5300` and
  `localhost:5400` in a local AppHost run. Before, their `migrate` resources
  claimed the same ports and left a dead proxy on them once they finished,
  so the dashboard showed the services unhealthy and the gateway answered
  `503 control-plane-unavailable`.
- The gateway answers its errors with Problem Details whatever the caller's
  `Accept` header asks for. Before, a caller accepting only `text/csv`, such
  as a usage export over its rate limit, got `500` with an empty body
  instead of `429`.
- The seeded tenant, plan and client of a local AppHost run take their
  values from `Parameters:seed-…` in the user secrets, with the documented
  values as defaults. Before, the defaults were fixed and a configured value
  was ignored, so a smaller plan for trying out the rate limit never applied.
- The gateway connects to Valkey while it starts instead of with its first
  request. Before, a burst of first requests to a fresh replica on a machine
  with few cores could time the connection out, and the whole burst passed
  without a rate limit although Valkey was up. A gateway that starts while
  Valkey is down now starts after the connect timeout. See
  [throttling](docs/operators/throttling.md).
- The registry connects to Valkey while it starts instead of with its first
  request, as the gateway does. Before, the first requests to a fresh
  registry waited for the connection, and on a machine with few cores they
  could time it out although Valkey was up. A registry that starts while
  Valkey is down now starts after the connect timeout. See
  [the registry](docs/operators/registry.md#when-the-registry-is-down).

### Security

- The gateway answers every request under `/modules/` without a valid token
  with `401`, before it routes. Before, an anonymous caller got `405` with an
  `Allow` header for a wrong method and `404` for an unknown path or module,
  and so learned which paths a module serves and which methods each accepts.
  A caller with a valid token still gets `404` and `405`.
- The gateway ignores `X-Forwarded-For` and `X-Forwarded-Proto` unless they
  come from a reverse proxy the operator trusts, configured under
  `TrustedProxies`. Before, the compose file let the gateway take them from
  any caller, who could so pass as another address or as having called over
  HTTPS. See [running behind a reverse proxy](docs/operators/reverse-proxy.md).
- Aspire is updated to 13.6.5, which fixes the elevation of privilege
  CVE-2026-120006 (GHSA-f7vh-h5g3-7jrh) in the AppHost. EF Core follows to
  10.0.14 with it.
