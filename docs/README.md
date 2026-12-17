# Documentation

Explanation and reference: how it works and why it was built that way. The
binding rules live in [`AGENTS.md`](../AGENTS.md), not here.

Arranged by reader. A directory exists once it has its first document.

## Operators — installing, configuring and running Homeport

| Document | About |
|---|---|
| [`operators/running-locally.md`](operators/running-locally.md) | Starting Homeport on one machine, with the AppHost or with Docker Compose |
| [`operators/upgrading.md`](operators/upgrading.md) | Upgrading an installation to the next release: the backup, the roles and settings a release adds, migrating, and the way back |
| [`operators/verifying-images.md`](operators/verifying-images.md) | The released images in GHCR, what a release carries, and verifying an image and its SBOM with `cosign.pub`, offline |
| [`operators/signing-key.md`](operators/signing-key.md) | Generating, configuring and rotating the gateway's signing key |
| [`operators/registry.md`](operators/registry.md) | The registry, the modules' registration keys and what happens while it is down |
| [`operators/control-plane.md`](operators/control-plane.md) | The control plane, preparing its database, the `migrate` step and the seed configuration |
| [`operators/metering.md`](operators/metering.md) | Metering, preparing its database and the broker users, what may be lost, retention, the usage export, its configuration and metrics |
| [`operators/throttling.md`](operators/throttling.md) | The rate limit per tenant: plan limits, the buckets in Valkey, failing open while Valkey is down, and the metrics |
| [`operators/reverse-proxy.md`](operators/reverse-proxy.md) | Running the gateway behind a reverse proxy, which proxies' forwarded headers it trusts, and its forwarding timeout |
| [`operators/admin-portal.md`](operators/admin-portal.md) | Signing in at the admin portal, its configuration, the client at your identity provider, TLS behind a reverse proxy, sessions and its error pages |
| [`operators/admin-api.md`](operators/admin-api.md) | The gateway's admin port for the admin API, the operator's tokens it accepts, its configuration, and why it stays unpublished |
| [`operators/identity-provider.md`](operators/identity-provider.md) | Connecting the identity provider whose client tokens the gateway accepts, and mapping its clients to tenants |
| [`operators/logging.md`](operators/logging.md) | What Homeport logs at which level, and how to change the level |
| [`operators/tracing.md`](operators/tracing.md) | The trace of a request from the gateway to metering, the span attributes and the request metrics |
| [`operators/api-docs.md`](operators/api-docs.md) | Switching the consolidated API docs on with `Gateway:Docs:Enabled`, what they expose and where they come from |
| [`operators/e-invoicing.md`](operators/e-invoicing.md) | Running the e-invoicing module: that it stores nothing, what it needs, its configuration, usage, health and logs |

## Module developers — building a module on the contract and the SDK

| Document | About |
|---|---|
| [`module-developers/declaring-a-manifest.md`](module-developers/declaring-a-manifest.md) | Declaring and serving a module's manifest with `Homeport.Sdk` |
| [`module-developers/registering-a-module.md`](module-developers/registering-a-module.md) | Registering a module, heartbeats, rolling updates and two major versions side by side |
| [`module-developers/module-token.md`](module-developers/module-token.md) | Validating the gateway's module token, requiring a scope per endpoint and reading the caller with `Homeport.Sdk` |
| [`module-developers/answering-errors.md`](module-developers/answering-errors.md) | Answering errors as Problem Details with `Homeport.Sdk` |
| [`module-developers/reporting-usage.md`](module-developers/reporting-usage.md) | Reporting how much a request counts with `Homeport.Sdk`, and what the gateway does with the report |
| [`module-developers/documenting-endpoints.md`](module-developers/documenting-endpoints.md) | Documenting a module's endpoints in its OpenAPI document, and checking it in a test |
| [`module-developers/watching-standards.md`](module-developers/watching-standards.md) | Declaring the external standards a module implements in `standards.json`, the generated standards page, and the issues the *Standards watch* workflow opens for them |
| [`module-developers/samples.md`](module-developers/samples.md) | Keeping sample documents with a module, the README that states what the module answers, and the test that holds both to it |

## API consumers — obtaining a token, calling modules, reading usage

| Document | About |
|---|---|
| [`api-consumers/obtaining-a-token.md`](api-consumers/obtaining-a-token.md) | Getting a client-credentials token and calling a module with it |
| [`api-consumers/calling-a-module.md`](api-consumers/calling-a-module.md) | The URL scheme for calling a module through the gateway |
| [`api-consumers/errors.md`](api-consumers/errors.md) | The error format, and what the gateway does to a module's errors |
| [`api-consumers/rate-limits.md`](api-consumers/rate-limits.md) | The rate limit of your tenant's plan, the RateLimit headers, and `429` with `Retry-After` |
| [`api-consumers/reading-usage.md`](api-consumers/reading-usage.md) | Reading your tenant's usage per hour or day from `/platform/v1/usage`, as JSON or CSV |
| [`api-consumers/e-invoicing.md`](api-consumers/e-invoicing.md) | The e-invoicing module at a glance: its two endpoints with a request and a response each, the rule sets and versions it supports, what it checks and what it rejects |
| [`api-consumers/validating-an-invoice.md`](api-consumers/validating-an-invoice.md) | Validating a received invoice with the e-invoicing module: the request, the report, rejected documents and what it counts |
| [`api-consumers/reading-an-invoice.md`](api-consumers/reading-an-invoice.md) | Reading a received invoice into the EN 16931 model with the e-invoicing module: the request, the response, how each syntax maps, and every field with its business term |
| [`api-consumers/api-docs.md`](api-consumers/api-docs.md) | The consolidated API docs at `/platform/docs`, and trying a request with a token from `curl` |

## Architecture — why Homeport is built the way it is

| Document | About |
|---|---|
| [`architecture/vision.md`](architecture/vision.md) | What Homeport is and is not, why it exists, and the target picture |
| [`architecture/architecture.md`](architecture/architecture.md) | The projects, the directory layout and why they are cut this way |
| [`architecture/data-model.md`](architecture/data-model.md) | One database with a schema and two roles per service, tenant-owned versus platform tables, row-level security, and the Valkey key layout |
| [`architecture/request-flow.md`](architecture/request-flow.md) | A call to a module, a platform request and an admin request as sequence diagrams, with every token on the way and what can fail at each step |
| [`architecture/metering.md`](architecture/metering.md) | How a request becomes usage, what is delivered and counted exactly once, and why there is no outbox |
| [`architecture/testing.md`](architecture/testing.md) | Why tests control their clocks, wait for signals and keep the end-to-end tests small |
| [`architecture/supply-chain.md`](architecture/supply-chain.md) | Which images are scanned and how, exceptions in `.trivyignore`, how a tag releases signed images, chiseled own images, and Dependabot updates of the digests |
| [`architecture/adr/`](architecture/adr/README.md) | Architecture decision records |

## Reference — normative specifications

| Document | About |
|---|---|
| [`reference/module-contract/`](reference/module-contract/README.md) | The language-neutral contract every module implements |
| [`reference/problems/`](reference/problems/README.md) | Homeport's problem types, one page each |
| [`reference/modules/e-invoicing/problems/unreadable-document.md`](reference/modules/e-invoicing/problems/unreadable-document.md) | The e-invoicing module's problem for a body that is not the XML or PDF its content type declares |
| [`reference/modules/e-invoicing/problems/unknown-syntax.md`](reference/modules/e-invoicing/problems/unknown-syntax.md) | The e-invoicing module's problem for XML in no invoice syntax it knows |
| [`reference/modules/e-invoicing/problems/pdf-without-invoice.md`](reference/modules/e-invoicing/problems/pdf-without-invoice.md) | The e-invoicing module's problem for a PDF that carries no embedded invoice |
| [`reference/modules/e-invoicing/problems/unknown-rule-set.md`](reference/modules/e-invoicing/problems/unknown-rule-set.md) | The e-invoicing module's problem for an invoice whose specification identifier names no rule set it knows |
| [`reference/modules/e-invoicing/rules.md`](reference/modules/e-invoicing/rules.md) | The business rules the e-invoicing module checks, each with its business term, severity and message; generated from its `rules.json` |
| [`reference/modules/e-invoicing/standards.md`](reference/modules/e-invoicing/standards.md) | The external standards the e-invoicing module implements, their versions and from when until when each is valid; generated from its `standards.json` |

## Maintainers — releasing Homeport

| Document | About |
|---|---|
| [`releasing.md`](releasing.md) | Cutting the changelog, tagging candidates and the release, removing a discarded candidate, and fixing an older line |

## Design

| Document | About |
|---|---|
| [`../design/`](../design/README.md) | The design system: tokens, icons, fonts, logos and illustrations |
