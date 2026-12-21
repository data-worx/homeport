# Architecture

The projects that exist in homeport today, how they are laid out, and
why they are cut this way. This document describes the current state. The
binding rules — the dependency direction, who may reference what — live in the
*Architecture* section of [`AGENTS.md`](../../AGENTS.md#architecture).

## Projects

<!-- One row per project. "May depend on" names the projects it references,
     or "nothing" for the centre. A project that is not in this table does not
     exist yet. -->

| Project | Role | May depend on |
|---|---|---|
| `Homeport.Aspire.AppHost` | The topology and its single source of truth: declares PostgreSQL with its init script, RabbitMQ with its init script and a user per service, Valkey, Keycloak, the gateway as two replicas with an internal admin endpoint, the registry, the control plane and metering with their `migrate` steps, the admin portal over HTTPS on a fixed port and the Echo and e-invoicing modules with their registration keys, links the portal's modules to the gateway's API docs in a local run, imports the Keycloak realm with generated client secrets and a dev operator's password, links the gateway's API docs in the dashboard, and generates `deploy/compose/` | `Homeport.Platform.Gateway.Api`, `Homeport.Platform.Registry.Api`, `Homeport.Platform.ControlPlane.Api`, `Homeport.Platform.Metering.Api`, `Homeport.Platform.Portal`, `Homeport.Modules.Echo.Api`, `Homeport.Modules.EInvoicing.Api`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Shared.ServiceDefaults` | What every service sets up the same way: OpenTelemetry over OTLP, including the service's own meter and Wolverine's traces and metrics, the names of the `homeport.*` span attributes, health endpoints, service discovery, resilient HTTP clients, and the forwarded headers a service applies only from the proxies it trusts | nothing |
| `Homeport.Shared.Authentication` | Validates the tokens the gateway issues: issuer, audience, expiry and ES256 signature against the gateway's JWKS, and the JWKS wire format, the module token's claim names and the admin scope both sides share; ships with the SDK | nothing |
| `Homeport.Shared.Contracts` | The types several services, the SDK and a Domain share: so far the result type, a value or an error with a business code | nothing |
| `Homeport.Shared.Client` | The wire types Homeport ships: the manifest and the registration of the module contract, the header a module reports its usage in, the read model and constants of the error format, Echo's batch request and response, the responses of Echo's `GET /v1/request` and `GET /v1/caller`, the e-invoicing module's validation report with its container and syntax as enums, and the usage export's response, path, scope and parameters, and the admin read of every tenant's usage | nothing |
| `Homeport.Shared.Internal` | What services share and Homeport never ships: the route table the registry serves the gateway, the client lookup of the control plane, `UsageRecorded` with the exchange and queue it travels through, and metering's service name, audience and OpenAPI path | nothing |
| `Homeport.Shared.Internal.Authorization` | The policies a platform service holds the gateway's tokens to: `gateway-service` for the gateway's service token, `admin` for the operator's caller token of scope `admin` without a tenant | `Homeport.Shared.Authentication` |
| `Homeport.Sdk` | What a .NET module needs to meet the module contract: the manifest, OpenAPI and health endpoints, registration and heartbeats at the registry, the module token on every other endpoint with a policy per scope and the caller it names, error responses as Problem Details, reporting how much a request counts, the module, tenant and client on every request's span, the common errors on every OpenAPI operation and a check of the OpenAPI document | `Homeport.Shared.Authentication`, `Homeport.Shared.Client`, `Homeport.Shared.ServiceDefaults`, `Homeport.Shared.Contracts` |
| `Homeport.Platform.Gateway.Domain` | The rules for a quantity a module reports: one pair of the route's own meter and a non-negative integer, `0` counting the request as nothing; a plan's rate limit and what a request's draw from its bucket tells the caller: allowed or when to retry, the quota, window, remaining requests and seconds until full; the consolidated API documents: per module only the routes the gateway serves, each from the document of the instance that wins it, under public paths, with prefixed colliding component names and a bearer scheme | `Homeport.Shared.Contracts` |
| `Homeport.Platform.Gateway.Application` | Decides whether a tenant's request passes its rate limit, on the token buckets it declares, and lets it pass while they cannot be reached | `Homeport.Platform.Gateway.Domain` |
| `Homeport.Platform.Gateway.Infrastructure` | Loads and checks the signing key, builds the JWKS and issues service tokens, which an HTTP client attaches to its calls to a platform service, and module tokens, which are also the caller tokens of a forwarded platform request, and the operator's caller tokens of scope `admin` for an admin request; reads the route table from the registry; looks clients up at the control plane and keeps each answer for a configurable time; publishes usage events through Wolverine to RabbitMQ, retries a failed send and counts one it drops or a reported quantity it rejects; reads the OpenAPI documents of module instances; keeps every tenant's token bucket in Valkey and draws from it with a script that runs inside Valkey, counts a request that passes while Valkey cannot be reached and warns about it at most once a minute | `Homeport.Platform.Gateway.Application`, `Homeport.Shared.Authentication`, `Homeport.Shared.Internal` |
| `Homeport.Platform.Gateway.Api` | The one entry point: polls the registry for the routes and forwards `/modules/{id}/{path}` with YARP on them, and `/platform/v1/usage` to metering on a configured route with a caller token and without metering it, to clients with a valid token of the operator's identity provider that the control plane knows and that grants the route's scope, serves the admin API under `/platform/v1/admin/...` on a port of its own only, for operator tokens with the configured admin claim, forwards it — the tenants, plans and clients to the control plane, the modules to the registry and the usage to metering — with a caller token of scope `admin` and neither throttles nor meters it, replaces the client's token with a module token, strips `X-Homeport-*` headers, applies forwarded headers only from trusted proxies, propagates `traceparent`, rejects a request over its tenant's rate limit with `429` and `Retry-After` before it is forwarded or metered and sets the RateLimit headers on every module response, tags a module request's span with tenant, client, module and meter and counts it in `homeport.gateway.requests`, publishes a usage event for every request it forwards with the quantity the module reported in `X-Homeport-Usage`, which it removes from the response, or the route's, holds every error response to Problem Details and serves the JWKS at `/.well-known/jwks.json`; when `Gateway:Docs:Enabled`, rebuilds the consolidated API docs whenever the routes change, the platform's from the documents of the platform services, read with a service token every 30 seconds, and serves them with Scalar at `/platform/docs` | `Homeport.Platform.Gateway.Infrastructure`, `Homeport.Shared.Client`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Platform.Registry.Domain` | The rules of registration: the manifest against the module contract, the supported contract versions, SemVer precedence, merging the routes of the live instances and comparing registration keys | nothing |
| `Homeport.Platform.Registry.Application` | Registering an instance, renewing it, building the routes and listing the modules with their instances, when each registration ends and the routes, on a store of instances and a source of keys it declares | `Homeport.Platform.Registry.Domain` |
| `Homeport.Platform.Registry.Infrastructure` | Keeps the instances in Valkey with a time to live, lists them with the time each has left, and reads the registration keys from configuration | `Homeport.Platform.Registry.Application` |
| `Homeport.Platform.Registry.Api` | Serves registration and heartbeat, authenticated by registration key, the route table for the gateway's service token only, and `GET /v1/admin/modules` for the operator's caller token of scope `admin` without a tenant | `Homeport.Platform.Registry.Infrastructure`, `Homeport.Shared.Authentication`, `Homeport.Shared.Client`, `Homeport.Shared.Internal`, `Homeport.Shared.Internal.Authorization`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Platform.ControlPlane.Domain` | The tenant with the rules of its name — required, at most 200 characters, unique among tenants compared case-sensitively — the plan with the rules of its name, alike, and of its limits — requests per second and burst, both positive — and that it is deleted only while no client uses it, the client with the rules of its registration — a client id that is required, at most 255 characters, taken as given and not yet registered, an existing tenant and plan — and of a change of its plan, the longest name and client id each allows, and the audit entry of an operator's change with the longest target a client id needs | `Homeport.Shared.Contracts` |
| `Homeport.Platform.ControlPlane.Application` | Looking a client up with its plan, listing, creating and renaming tenants, listing, creating, changing and deleting plans, and listing, registering, moving to another plan and removing clients on behalf of an operator, each change with its audit entry, on a lookup and a store it declares | `Homeport.Platform.ControlPlane.Domain` |
| `Homeport.Platform.ControlPlane.Infrastructure` | Keeps tenants, plans, clients and audit entries in the schema `control_plane` with EF Core, mapped by entity configurations, looks a client up with its plan, stores a tenant's, a plan's or a client's change and its audit entry in one transaction and catches a name or client id taken meanwhile by the unique index or primary key, a plan a client started using meanwhile, and a plan deleted under a client meanwhile, by the foreign key, holds the migrations, takes `UPDATE` and `DELETE` on the audit table back from the app role, and brings the seeded tenant, plan and client in line with the configuration | `Homeport.Platform.ControlPlane.Application` |
| `Homeport.Platform.ControlPlane.Api` | Serves `GET /clients/{clientId}` for the gateway's service token only, `GET`, `POST` and `PUT` under `/v1/admin/tenants` and `GET`, `POST`, `PUT` and `DELETE` under `/v1/admin/plans` and `/v1/admin/clients` and its audit log at `GET /v1/admin/control-plane/audit` for the operator's caller token of scope `admin` without a tenant, answering a broken rule with a validation problem at its field and deleting a plan in use with `plan-in-use`, and as `migrate` applies its migrations and seeds one tenant, plan and client | `Homeport.Platform.ControlPlane.Infrastructure`, `Homeport.Shared.Authentication`, `Homeport.Shared.Client`, `Homeport.Shared.Internal`, `Homeport.Shared.Internal.Authorization`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Platform.Metering.Domain` | The usage event, its hourly and daily aggregates, the rule that buckets usage by the UTC hour and day, the query of an export with its rules, a tenant's total of an aggregate, and the audit entry | `Homeport.Shared.Contracts` |
| `Homeport.Platform.Metering.Application` | Recording an event once and adding it to its aggregates, reading a tenant's aggregates for an export, and reading every tenant's aggregates for the operator with the audit entry that records the read, on a store and readers it declares | `Homeport.Platform.Metering.Domain` |
| `Homeport.Platform.Metering.Infrastructure` | Keeps the events and aggregates in the schema `metering` with EF Core, filtered to one tenant by query filters and row-level security, records an event in one transaction that a duplicate leaves unchanged, reads the aggregates of one tenant, reads every tenant's as the admin role and writes the read's audit entry in the same transaction, and holds the migrations with the row-level security, the admin role's policy and the privileges of the audit table | `Homeport.Platform.Metering.Application` |
| `Homeport.Platform.Metering.Api` | Consumes `UsageRecorded` from RabbitMQ through Wolverine, acknowledging it only once recorded, counts consumed events in `homeport.metering.events`, tags the consumer's span with the event's tenant, client, module and meter, serves a tenant's usage at `GET /v1/usage` as JSON or CSV to caller tokens of the gateway that grant `usage.read`, every tenant's usage at `GET /v1/admin/usage` and its audit log at `GET /v1/admin/metering/audit` to the operator's caller token of scope `admin` without a tenant, its OpenAPI document to the gateway's tokens, as `migrate` applies its migrations, and as `codegen` writes the handler code Wolverine loads, which it never compiles at start-up | `Homeport.Platform.Metering.Infrastructure`, `Homeport.Shared.Authentication`, `Homeport.Shared.Client`, `Homeport.Shared.Internal`, `Homeport.Shared.Internal.Authorization`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Platform.Portal` | The admin portal, Blazor Server on MudBlazor with the design kit's theme, fonts and logos linked from `design/`: signs the operator in with OIDC, authorization code and PKCE, requires the configured claim on every page, refuses a sign-in over plain HTTP, applies forwarded headers only from trusted proxies, shows the shell with the operator's name and sign-out, lists, creates and renames tenants, lists, creates, changes and deletes plans, and lists by tenant, registers, moves to another plan and removes clients, lists the registered modules with their instances and routes, linked to their API docs where configured, shows every tenant's usage per module and meter for a period with downloads as CSV and JSON, and shows the audit logs of the control plane and metering merged by time, marking a service that does not answer, through the gateway's admin API with the operator's access token, which each circuit renews with the refresh token before it expires, shows the admin API's Problem Details with the errors at their form fields, and answers a browser with sign-in, access denied, not found and error pages that show the trace id | `Homeport.Shared.Client`, `Homeport.Shared.ServiceDefaults` |
| `Homeport.Modules.Echo.Domain` | The rule how much a batch counts: one per item, and at least one item | `Homeport.Shared.Contracts` |
| `Homeport.Modules.Echo.Application` | Returning a batch with the quantity it counts as | `Homeport.Modules.Echo.Domain` |
| `Homeport.Modules.Echo.Infrastructure` | Empty: Echo reaches nothing outside its process | `Homeport.Modules.Echo.Application` |
| `Homeport.Modules.Echo.Api` | The reference module: declares its manifest, serves `POST /v1/echo` and `POST /v1/echo/batch`, which reports one in the meter `items` per item, to callers with `echo.invoke`, declares its problem types, shows the headers it received at `GET /v1/request` and the caller the module token names at `GET /v1/caller` | `Homeport.Modules.Echo.Infrastructure`, `Homeport.Sdk`, `Homeport.Shared.Client` |
| `Homeport.Modules.EInvoicing.Domain` | The containers a document arrives in, the invoice syntaxes EN 16931 binds to, the rule which syntax a root element names, the embedded rule-set catalog and the rules which rule set an invoice claims, the semantic model of EN 16931 with the embedded catalog of its business terms, and the readers of UBL and CII into it | `Homeport.Shared.Contracts` |
| `Homeport.Modules.EInvoicing.Application` | Inspecting a document: an XML document to its end without a DTD, a PDF by its header and its embedded invoice; and reading the invoice into the semantic model of EN 16931 | `Homeport.Modules.EInvoicing.Domain` |
| `Homeport.Modules.EInvoicing.Infrastructure` | Empty: the module is stateless and reaches nothing outside its process | `Homeport.Modules.EInvoicing.Application` |
| `Homeport.Modules.EInvoicing.Api` | The e-invoicing module: declares its manifest, serves `POST /v1/validate` to callers with `e-invoicing.validate` and `POST /v1/read` to callers with `e-invoicing.read`, both of which take the raw document as XML or PDF, reports one in the meter `documents` per processed document and none per rejected one, and declares its problem types | `Homeport.Modules.EInvoicing.Infrastructure`, `Homeport.Sdk`, `Homeport.Shared.Client` |
| `Architecture.Tests` | Asserts the layout, naming and reference rules of `dotnet.layout` as `AGENTS.md` narrows them, each also against a fixture tree that breaks it (solution folder `/Tests/`) | — |
| `Homeport.Aspire.AppHost.Tests.Integration` | Starts the AppHost, waits for every resource to become healthy and for `migrate` to complete before the control plane, reads Echo's manifest, gets tokens from Keycloak and calls Echo and the e-invoicing module through the gateway, Echo with and without a token, without `echo.invoke` and as a client the control plane does not know, reads the tenant and client Echo's module token names, calls Echo directly without a token, reads the gateway's JWKS, opens the API docs the dashboard links the gateway to, reads the usage metering aggregated for a call to Echo and for a batch whose quantity Echo reports, compares the usage exported through the gateway as JSON and CSV with the events metering recorded, checks that the report does not reach the caller, exceeds the seeded plan's rate limit through the gateway and through both replicas directly, registers a client through the admin API as the dev operator and calls Echo with it, checks that the gateway, the portal and Keycloak are the only external endpoints and that the gateway's admin endpoint is internal and serves nothing but the admin API, and stops Echo or the registry to assert the routes end to end; needs Docker | `Homeport.Aspire.AppHost` |
| `Homeport.Modules.Echo.Api.Tests.Integration` | Runs Echo in memory behind a stand-in gateway's JWKS and asserts its manifest, health, echo, batch, request and caller endpoints with and without a module token and scope, and its OpenAPI document, including the descriptions of its `Homeport.Shared.Client` types | `Homeport.Modules.Echo.Api` |
| `Homeport.Modules.Echo.Domain.Tests.Unit` | Asserts how much a batch counts and that an empty one is rejected | `Homeport.Modules.Echo.Domain` |
| `Homeport.Modules.Echo.Application.Tests.Unit` | Asserts that a batch comes back in its order with its quantity, and that an empty one fails | `Homeport.Modules.Echo.Application` |
| `Homeport.Modules.EInvoicing.Api.Tests.Integration` | Runs the e-invoicing module in memory behind a stand-in gateway's JWKS and asserts its manifest, health, its OpenAPI document with the wire values of its enums, the syntax it reports for each known root element, the invoice `read` returns with its amounts as written and its attachments without content, its problems for a DTD, a body that is not XML or not a PDF and an unknown root element, the usage it reports, `415` for another content type and `403` without the scope | `Homeport.Modules.EInvoicing.Api` |
| `Homeport.Modules.EInvoicing.Domain.Tests.Unit` | Asserts which namespace and root element name which syntax, and that every other pair is an unknown syntax, which rule set an invoice claims, that the model has a member for every business term of the catalog, and that UBL and CII read the same invoice into equal models | `Homeport.Modules.EInvoicing.Domain` |
| `Homeport.Modules.EInvoicing.Application.Tests.Unit` | Asserts the syntax of a well-formed invoice, that a DTD, a body that is not XML, an empty or unclosed document and a PDF without its header are unreadable, that a PDF is recognised by its header, and that reading returns the invoice of an XML document and of a PDF | `Homeport.Modules.EInvoicing.Application` |
| `Homeport.Platform.ControlPlane.Infrastructure.Tests.Integration` | Asserts that the schema's ER diagram names every table and column of the model, and, against a throwaway PostgreSQL migrated as the owner role, that a tenant is stored together with its audit entry, that neither is stored when another tenant took the name meanwhile, and that two names differing only in case are both stored, and alike for a plan, that a plan a client uses is neither deleted nor its audit entry stored, that a client is listed by tenant, stored with its audit entry, and stored without it neither when its id was registered meanwhile nor when its plan is gone, and that the audit target fits the longest client id; needs Docker | `Homeport.Platform.ControlPlane.Infrastructure` |
| `Homeport.Platform.ControlPlane.Api.Tests.Integration` | Runs `migrate` and the control plane against a throwaway PostgreSQL prepared by the init script and asserts the client lookup with its token and error responses, the tenants, plans and clients of the admin API with their status codes, problems and audit entries, the audit log with its filters and pages, that only the operator's caller token reaches them, that `migrate` seeds exactly once and fails on an invalid seed, that the app role has no DDL rights, and that it may add and read audit entries but neither change nor delete them; needs Docker | `Homeport.Platform.ControlPlane.Api` |
| `Homeport.Platform.ControlPlane.Domain.Tests.Unit` | Asserts the rules of a tenant's name: required, at most 200 characters, unique among tenants but case-sensitive, without surrounding whitespace, on creating and on renaming; the same of a plan's name, that its rate and burst are positive, that a plan in use is not deleted, the rules of a client's registration and of a change of its plan, that the longest client id fits the audit target, and the rules of an audit log query and its cursor | `Homeport.Platform.ControlPlane.Domain` |
| `Homeport.Platform.Gateway.Api.Tests.Integration` | Runs the gateway in memory against a stand-in module, registry, identity provider, control plane and metering and asserts which tokens, clients and scopes it accepts, the module token it forwards, what it forwards on which routes, how it polls the registry, the error responses it answers with, the JWKS it serves, the span attributes and request counts of a module request, that its metrics carry only bounded labels, the usage events it publishes with the quantity a module reports or the route's, the reports it rejects and removes, the `429`, `Retry-After` and RateLimit headers it answers with, that it neither meters a rejected request nor throttles one while Valkey is unreachable, that its errors read as `ProblemResponse` without loss, the consolidated API docs it serves, keeps and switches off, the platform's from metering's document read with a service token, that it forwards the usage export to metering with a caller token, throttles it and does not meter it, that it serves the admin API on the admin port only, answers it on the public port like an unknown path, refuses a token without the admin claim, forwards the operator's caller token, the tenant, plan, client and audit endpoints to the control plane, and the usage and audit endpoints to metering, and that it does not start without a signing key or an identity provider | `Homeport.Platform.Gateway.Api` |
| `Homeport.Platform.Gateway.Application.Tests.Unit` | Asserts that a request is decided on the bucket it drew from, and passes undecided while the buckets are unavailable | `Homeport.Platform.Gateway.Application` |
| `Homeport.Platform.Gateway.Domain.Tests.Unit` | Asserts which reported quantities are accepted and why one is rejected, the limits a plan's rate limit takes and what a draw from its bucket tells the caller, and what a consolidated API document keeps, rewrites and leaves out | `Homeport.Platform.Gateway.Domain` |
| `Homeport.Platform.Gateway.Infrastructure.Tests.Unit` | Asserts the checks on the signing and module token configuration, the service tokens and their renewal, the module tokens and the operator's caller tokens, the cached client lookup at the control plane, the retry delays of usage events, and that an outage of Valkey is warned about at most once per interval | `Homeport.Platform.Gateway.Infrastructure` |
| `Homeport.Platform.Gateway.Infrastructure.Tests.Integration` | Publishes usage events to a throwaway RabbitMQ and asserts that they arrive and that one the broker does not take is counted as dropped; draws from token buckets in a throwaway Valkey and asserts that parallel draws never take more than a bucket holds, a bucket per tenant, its expiry, and that a stopped Valkey is reported and counted; needs Docker | `Homeport.Platform.Gateway.Infrastructure` |
| `Homeport.Platform.Metering.Domain.Tests.Unit` | Asserts the UTC hour and day buckets, either side of midnight, what an event adds to its aggregates, the rules of an export's query, and the rules of an audit log query and its cursor | `Homeport.Platform.Metering.Domain` |
| `Homeport.Platform.Metering.Application.Tests.Unit` | Asserts that recording hands the store the event with its increments and reports a duplicate, and the audit entry of an operator's usage read | `Homeport.Platform.Metering.Application` |
| `Homeport.Platform.Metering.Infrastructure.Tests.Integration` | Asserts recording and duplicates in a throwaway PostgreSQL prepared by the init script, which buckets an export reads, the cross-tenant leakage tests through EF Core and raw SQL as the app role and of the export, that the admin role reads every tenant's aggregates, reads no events and writes no usage table, that both roles may add and read audit entries but neither change nor delete them, and that the schema's ER diagram names every table and column of the model; needs Docker | `Homeport.Platform.Metering.Infrastructure` |
| `Homeport.Platform.Metering.Api.Tests.Integration` | Runs `migrate` and metering against a throwaway PostgreSQL and RabbitMQ and asserts that a published event is aggregated, that one delivered twice counts once, what `homeport.metering.events` counts, the attributes of the consumer's span, that its metrics carry only bounded labels, and the usage export as JSON and CSV with the tokens it accepts and refuses and the cross-tenant leakage test of two tenants, the operator's usage read of every tenant or one with the tokens it refuses and one audit entry per read, the audit log with its filters and pages and the tokens it refuses, and its OpenAPI document of the export, served to a token only; needs Docker | `Homeport.Platform.Metering.Api` |
| `Homeport.Platform.Portal.Tests.Integration` | Runs the portal in memory against an identity provider it never calls and asserts that it serves the design kit's files, sends an anonymous request to the sign-in page and its button to the provider with a code challenge, refuses a sign-in over plain HTTP without a trusted proxy, returns only to its own pages, sends a user without the claim to the access denied page, shows the trace id there and on the not found page, sets its cookies `Secure`, `HttpOnly` and `Lax`, and shows the operator's name in the shell | `Homeport.Platform.Portal` |
| `Homeport.Platform.Portal.Tests.Unit` | Renders the tenants, plans, clients, modules, usage and audit log pages with bUnit against a stand-in admin API and asserts the list, the tenant filter of the clients, the instances and routes of a module and its docs link, the usage per tenant, module and meter with its totals, its filters and its downloads, the audit entries of both services merged by time with their filters, paging and a service that answers with a problem, the empty state, a validation problem at its field, the title, detail and trace id of any other problem, and the `plan-in-use` problem after a delete; asserts that the client of the admin API sends the operator's token below `/platform`, deletes a plan and removes a client without a response body, escapes a client id in the path, asks for one tenant's clients with the query, asks for the usage with its filters and for an export in its media type, reads Problem Details, asks for each audit log with its filters, describes an unreachable API and one that did not answer in time and asks for a new sign-in on `401` or without a token, and that the operator's tokens are read from the cookie once per circuit and renewed with the refresh token shortly before they expire | `Homeport.Platform.Portal` |
| `Homeport.Platform.Registry.Domain.Tests.Unit` | Asserts the manifest rules, SemVer precedence, how the routes of several instances merge and the key comparison | `Homeport.Platform.Registry.Domain` |
| `Homeport.Platform.Registry.Application.Tests.Unit` | Asserts registering, renewing, building the routes and listing the modules on an in-memory store and a fake clock | `Homeport.Platform.Registry.Application` |
| `Homeport.Platform.Registry.Infrastructure.Tests.Unit` | Asserts the checks on the configured registration keys | `Homeport.Platform.Registry.Infrastructure` |
| `Homeport.Platform.Registry.Infrastructure.Tests.Integration` | Asserts keeping, renewing, listing with the time left and expiring instances in a throwaway Valkey; needs Docker | `Homeport.Platform.Registry.Infrastructure` |
| `Homeport.Platform.Registry.Api.Tests.Integration` | Runs the registry in memory against a throwaway Valkey and asserts registration, heartbeat, the route table and the admin list of modules with their keys, tokens and error responses; needs Docker | `Homeport.Platform.Registry.Api` |
| `Homeport.Sdk.Tests.Unit` | Asserts the registration settings, the module version, the problem type rules, the OpenAPI document check, reading the caller from a module token, tagging a request's span with it and reporting usage | `Homeport.Sdk` |
| `Homeport.Sdk.Tests.Integration` | Runs a module built with the SDK in memory and asserts its endpoints, which module tokens and scopes it accepts, error responses, that they read as `ProblemResponse` without loss, the errors its OpenAPI document lists, and its registration and heartbeats against a stand-in registry | `Homeport.Sdk` |
| `Homeport.Shared.Authentication.Tests.Unit` | Asserts which tokens the validation accepts and rejects, and that the JWKS carries public keys only | `Homeport.Shared.Authentication` |
| `Homeport.Shared.Authentication.Tests.Integration` | Runs a service that accepts gateway tokens against a stand-in JWKS, including a key published after it was read | `Homeport.Shared.Authentication` |
| `Homeport.Shared.Contracts.Tests.Unit` | Asserts the result type | `Homeport.Shared.Contracts` |
| `Homeport.Shared.Internal.Authorization.Tests.Unit` | Asserts which tokens the gateway-service and admin policies accept and refuse | `Homeport.Shared.Internal.Authorization` |
| `Homeport.Shared.ServiceDefaults.Tests.Integration` | Asserts the health endpoints outside Development, and whose forwarded headers a service applies | `Homeport.Shared.ServiceDefaults` |
| `Homeport.Testing` | The test library of `dotnet.tests`, holding no tests: the stand-in gateway, the test signing key, the metric label recorder, the ER diagram reader, the hybrid PDFs and sample invoices of the e-invoicing tests, the throwaway Valkey and the pinned images of PostgreSQL, RabbitMQ and Valkey the test projects start | `Homeport.Shared.Authentication` |

The gateway, the registry, the control plane, metering and the admin portal are the only platform services so far. The target picture is in
[vision.md](vision.md); the binding layout is in
[`AGENTS.md`](../../AGENTS.md#architecture).

## Directory layout

```text
Homeport.slnx
Directory.Build.targets   adds the public API analyzer where a project opts in
Directory.Packages.props
deploy/
  compose/                generated from the AppHost, never edited
  postgres/init/          schemas and roles, run once by PostgreSQL
  rabbitmq/init/          a broker user per service, written on every start
dotnet-tools.json         dotnet-ef for adding migrations
src/
  Directory.Build.props
  Aspire/
    Homeport.Aspire.AppHost/
  Modules/
    Echo/
      Homeport.Modules.Echo.Domain/
      Homeport.Modules.Echo.Application/
      Homeport.Modules.Echo.Infrastructure/
      Homeport.Modules.Echo.Api/
    EInvoicing/
      Homeport.Modules.EInvoicing.Domain/
      Homeport.Modules.EInvoicing.Application/
      Homeport.Modules.EInvoicing.Infrastructure/
      Homeport.Modules.EInvoicing.Api/
  Platform/
    ControlPlane/
      Homeport.Platform.ControlPlane.Domain/
      Homeport.Platform.ControlPlane.Application/
      Homeport.Platform.ControlPlane.Infrastructure/
      Homeport.Platform.ControlPlane.Api/
    Gateway/
      Homeport.Platform.Gateway.Domain/
      Homeport.Platform.Gateway.Application/
      Homeport.Platform.Gateway.Infrastructure/
      Homeport.Platform.Gateway.Api/
    Metering/
      Homeport.Platform.Metering.Domain/
      Homeport.Platform.Metering.Application/
      Homeport.Platform.Metering.Infrastructure/
      Homeport.Platform.Metering.Api/
    Portal/
      Homeport.Platform.Portal/
    Registry/
      Homeport.Platform.Registry.Domain/
      Homeport.Platform.Registry.Application/
      Homeport.Platform.Registry.Infrastructure/
      Homeport.Platform.Registry.Api/
  Sdk/
    Homeport.Sdk/
  Shared/
    Homeport.Shared.Authentication/
    Homeport.Shared.Client/
    Homeport.Shared.Contracts/
    Homeport.Shared.Internal/
    Homeport.Shared.Internal.Authorization/
    Homeport.Shared.ServiceDefaults/
  Tests/
    Architecture.Tests/
    Homeport.Aspire.AppHost.Tests.Integration/
    Homeport.Modules.Echo.Api.Tests.Integration/
    Homeport.Modules.Echo.Application.Tests.Unit/
    Homeport.Modules.Echo.Domain.Tests.Unit/
    Homeport.Modules.EInvoicing.Api.Tests.Integration/
    Homeport.Modules.EInvoicing.Application.Tests.Unit/
    Homeport.Modules.EInvoicing.Domain.Tests.Unit/
    Homeport.Platform.ControlPlane.Api.Tests.Integration/
    Homeport.Platform.ControlPlane.Domain.Tests.Unit/
    Homeport.Platform.ControlPlane.Infrastructure.Tests.Integration/
    Homeport.Platform.Gateway.Api.Tests.Integration/
    Homeport.Platform.Gateway.Application.Tests.Unit/
    Homeport.Platform.Gateway.Domain.Tests.Unit/
    Homeport.Platform.Gateway.Infrastructure.Tests.Integration/
    Homeport.Platform.Gateway.Infrastructure.Tests.Unit/
    Homeport.Platform.Metering.Api.Tests.Integration/
    Homeport.Platform.Metering.Application.Tests.Unit/
    Homeport.Platform.Metering.Domain.Tests.Unit/
    Homeport.Platform.Metering.Infrastructure.Tests.Integration/
    Homeport.Platform.Portal.Tests.Integration/
    Homeport.Platform.Portal.Tests.Unit/
    Homeport.Platform.Registry.Api.Tests.Integration/
    Homeport.Platform.Registry.Application.Tests.Unit/
    Homeport.Platform.Registry.Domain.Tests.Unit/
    Homeport.Platform.Registry.Infrastructure.Tests.Integration/
    Homeport.Platform.Registry.Infrastructure.Tests.Unit/
    Homeport.Sdk.Tests.Integration/
    Homeport.Sdk.Tests.Unit/
    Homeport.Shared.Authentication.Tests.Integration/
    Homeport.Shared.Authentication.Tests.Unit/
    Homeport.Shared.Contracts.Tests.Unit/
    Homeport.Shared.Internal.Authorization.Tests.Unit/
    Homeport.Shared.ServiceDefaults.Tests.Integration/
    Homeport.Testing/
```

## Why it is cut this way

- Services and modules are separate deployables, so each is a stack of its
  own in the sense of `dotnet.layout`, grouped under `src/Platform/` and
  `src/Modules/`
  ([ADR-0003](adr/0003-service-granularity-and-module-contract.md)). A
  service without business rules may stay a single project, as the admin
  portal does: it reaches the platform only through the gateway's admin API and
  decides nothing itself. The control
  plane is cut into layers ahead of the admin API, whose rules — a plan is
  deleted only while no client uses it, a rate is positive — belong in its
  Domain. The registry
  has rules of its own — checking a manifest, merging the manifests of the
  live instances — so it is cut into layers, and so is the gateway, whose
  rules decide what a reported quantity is worth and what a tenant's rate
  limit tells a caller. Metering is cut from the start: bucketing
  usage and counting each event once are business rules.
- A business module is cut from the start, even when a layer is still empty,
  as in Echo. The cut is the shape every module takes, and Echo is the
  module others copy.
- The SDK depends on the service defaults, so a module built with it gets
  the same telemetry and health endpoints as a platform service without
  wiring them itself.
- Validating gateway tokens lives in `src/Shared/`, not in the gateway: the
  platform services and, through the SDK, the modules validate the same way
  against the same constants, while only the gateway holds a signing key.
- The types a Domain shares with the SDK and the other services live in
  `Homeport.Shared.Contracts`: it references nothing beyond the BCL, so every
  project may reference it, a Domain included, and it ships with the SDK
  because the SDK references it.
- The route table the registry serves the gateway lives in
  `Homeport.Shared.Internal`: both services need it, no caller outside
  Homeport ever does, so it is never shipped. `UsageRecorded` lives there
  for the same reason: the gateway publishes it and metering consumes it.
- The policies that tell the gateway's service token from the operator's
  caller token live in `Homeport.Shared.Internal.Authorization`: every
  platform service with an admin endpoint needs them, and a module never
  does, so they stay out of `Homeport.Shared.Authentication`, which ships
  with the SDK.
- The registry's domain is the single source of the manifest rules. A
  module learns about a broken manifest from the registry's answer, so the
  rules cannot drift between the SDK and the registry, and a module in
  another language is checked the same way.
- The wire types callers and modules both need live in
  `Homeport.Shared.Client`, which references nothing, so a caller takes them
  without taking ASP.NET or the SDK
  ([ADR-0018](adr/0018-where-wire-types-live.md)). The SDK, every Shared
  project it references and `Homeport.Shared.Client` list their public API in
  `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, so every change to
  what Homeport ships is a line in a pull request.
- Only a host references the SDK. A Domain, Application or Infrastructure
  reaches what it needs through `Homeport.Shared.Contracts` or an interface,
  so the inner layers stay free of the module contract's wiring.
