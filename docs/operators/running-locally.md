# Running Homeport locally

Two ways to start Homeport on one machine: through the .NET Aspire AppHost,
which is how Homeport is developed, and through the generated Docker Compose
file, which is how it is deployed without .NET.

Today both start the infrastructure — PostgreSQL, RabbitMQ, Valkey and
Keycloak — the gateway, the registry, the control plane, metering, the
admin portal, the Echo module and the e-invoicing module.
Homeport's other services follow
with the next milestones.

Keycloak is part of this setup for development and tests only. In a real
installation the operator brings their own identity provider.

## Prerequisites

- Docker, running
- For the AppHost: the .NET 10 SDK, and a trusted development certificate
  (`dotnet dev-certs https --trust`, once per machine)
- For Compose: a shell with `openssl` — on Windows, Git Bash
- On Windows: Smart App Control switched off; see
  [Smart App Control](#smart-app-control)

## With the AppHost

From the repository root:

```bash
dotnet run --project src/Aspire/Homeport.Aspire.AppHost
```

In Visual Studio or Rider, make `Homeport.Aspire.AppHost` the startup project and
start it; the IDE opens the dashboard itself. Both use the launch profile
`https`; the profile `http` runs without TLS.

The output names the dashboard with a login link:

```text
  Dashboard:  https://localhost:17000/login?t=<token>
```

Open the login link. The dashboard lists `postgres`, `rabbitmq`, `valkey`,
`keycloak`, `registry`, `echo`, `e-invoicing`, `gateway`, `control-plane-migrate`,
`control-plane`, `metering-migrate`, `metering` and `portal`; each reaches the state
*Healthy* within a minute, longer on the first run while the images are
pulled. `control-plane-migrate` instead reaches *Finished* once it has
migrated and seeded the control plane's database, and `control-plane` starts
only then; see [the control plane](control-plane.md). `metering-migrate` and
`metering` do the same for metering; see [metering](metering.md). Each
module registers at the registry once it has started, and the gateway routes to it
a few seconds later; see [the registry](registry.md). The gateway runs as two
replicas, which share every tenant's rate limit; see
[throttling](throttling.md).

The gateway and the admin portal are the only Homeport services with an
external endpoint; the gateway's address is in the dashboard, the portal is
at <https://localhost:7400>. Keycloak is reachable from the host too, at
<http://localhost:8080>, so a client can get a token there. Call Echo through
the gateway with a token, as
[obtaining a token](../api-consumers/obtaining-a-token.md) describes.

`Ctrl+C` stops everything and removes the containers.

### Credentials

The AppHost generates the passwords of all four, the passwords of the
database roles of the control plane and metering, the passwords of the
broker users of the gateway and metering, the gateway's signing key and
a registration key per module on its first start and keeps them in the .NET user secrets of the AppHost
project, on your machine only.
List them from the repository root:

```bash
dotnet user-secrets list --project src/Aspire/Homeport.Aspire.AppHost
```

```text
Parameters:valkey-password = …
Parameters:rabbitmq-password = …
Parameters:postgres-password = …
Parameters:keycloak-password = …
Parameters:local-client-secret = …
Parameters:unmapped-client-secret = …
Parameters:registered-client-secret = …
Parameters:admin-api-test-secret = …
Parameters:gateway-signing-key = -----BEGIN PRIVATE KEY-----…
Parameters:echo-registration-key = …
Parameters:e-invoicing-registration-key = …
Parameters:control-plane-owner-password = …
Parameters:control-plane-app-password = …
Parameters:metering-owner-password = …
Parameters:metering-app-password = …
Parameters:gateway-rabbitmq-password = …
Parameters:metering-rabbitmq-password = …
Parameters:portal-client-secret = …
Parameters:operator-password = …
```

The dashboard shows the same values under the parameter resources, masked
until revealed. `gateway-signing-key` is the key the gateway signs its tokens
with, under the key id `local`; see [the gateway's signing key](signing-key.md).
`echo-registration-key` and `e-invoicing-registration-key` are the keys
Echo and the e-invoicing module register with; see
[the registry](registry.md). The two `control-plane-` and the two
`metering-` `-owner-` and `-app-` passwords belong to the database roles the
services migrate and run as; the two `-rabbitmq-` passwords to the broker
users of the gateway and metering, see [metering](metering.md). The two
`-client-secret` values are the secrets of the Keycloak clients the
gateway accepts tokens of; see
[connecting an identity provider](identity-provider.md).
`portal-client-secret` is the secret of the portal's client, and
`operator-password` the password of the dev operator; see
[signing in to the portal](#signing-in-to-the-portal).

The seeded tenant, plan and client are parameters too, with fixed defaults:
tenant `3f6c1b9e-2d4a-4e8f-9b7c-5a1d0e2f4c61`, plan
`8a2e4c6d-1f3b-4a5c-9d7e-0b1c2d3e4f50` with 10 requests per second and a
burst of 20, and the client `local-client`. A value under
`Parameters:seed-…` in the user secrets overrides its default, for example
a smaller plan:

```bash
dotnet user-secrets set "Parameters:seed-plan-requests-per-second" 1 --project src/Aspire/Homeport.Aspire.AppHost
dotnet user-secrets set "Parameters:seed-plan-burst" 5 --project src/Aspire/Homeport.Aspire.AppHost
```

`control-plane-migrate` brings the plan in line on the next start.

Keycloak's admin console is at <http://localhost:8080/admin>. Sign in as
`admin` with `keycloak-password`. Keycloak takes the longest of the four to
become healthy, around half a minute. It imports the realm `homeport` from
[`deploy/keycloak/realms/`](../../deploy/keycloak/realms/homeport-realm.json)
on its first start.

### Signing in to the portal

Open <https://localhost:7400> and choose *Sign in with your company
account*. Keycloak asks for a user: sign in as `operator` with the value of
`operator-password`. The portal shows its shell with *Dev Operator* in the
app bar; *Sign out* is in the menu under the name. See
[the admin portal](admin-portal.md).

Read the password from the user secrets, in PowerShell:

```powershell
cd D:\path\to\homeport
dotnet user-secrets list --project src\Aspire\Homeport.Aspire.AppHost | Select-String operator-password
```

or in bash:

```bash
cd /path/to/homeport
dotnet user-secrets list --project src/Aspire/Homeport.Aspire.AppHost | grep operator-password
```

Both print one line, `Parameters:operator-password = <password>`.

## With Docker Compose

The compose file in [`deploy/compose/`](../../deploy/compose/) is generated
from the AppHost. Do not edit it; a change belongs in the AppHost, and the
`compose` gate fails until the file is regenerated.

To run a released version, take `homeport-deploy-<version>.tar.gz` from its
[GitHub release](https://github.com/data-worx/homeport/releases): its
compose file runs the released images, pinned by digest, so the `_IMAGE`
lines below are not needed. Verify the images first, as
[verifying an image](verifying-images.md) describes.

To run the source of this checkout, build the images of the gateway, the
registry, the control plane, metering, the portal, the Echo module and the
e-invoicing module locally first,
from the repository root:

```bash
dotnet publish src/Platform/Gateway/Homeport.Platform.Gateway.Api -t:PublishContainer
dotnet publish src/Platform/Registry/Homeport.Platform.Registry.Api -t:PublishContainer
dotnet publish src/Platform/ControlPlane/Homeport.Platform.ControlPlane.Api -t:PublishContainer
dotnet publish src/Platform/Metering/Homeport.Platform.Metering.Api -t:PublishContainer
dotnet publish src/Platform/Portal/Homeport.Platform.Portal -t:PublishContainer
dotnet publish src/Modules/Echo/Homeport.Modules.Echo.Api -t:PublishContainer
dotnet publish src/Modules/EInvoicing/Homeport.Modules.EInvoicing.Api -t:PublishContainer
```

The last line of each names its image:

```text
… "homeport-gateway:latest" …
… "homeport-registry:latest" …
… "homeport-control-plane:latest" …
… "homeport-metering:latest" …
… "homeport-portal:latest" …
… "homeport-module-echo:latest" …
… "homeport-module-e-invoicing:latest" …
```

The compose file reads its settings from `deploy/compose/.env`, which is never
committed. Create it once, from the repository root, with
[`create-env.sh`](../../deploy/compose/create-env.sh):

```bash
bash deploy/compose/create-env.sh
cd deploy/compose
```

It writes the images and ports, a random password for every `_PASSWORD`
variable listed in `.env.example`, a signing key for the gateway, as
[the gateway's signing key](signing-key.md) describes, a registration key
per module, as [the registry](registry.md) describes, the directories of the
database and broker init scripts and the Keycloak realm, a random secret for
every `_SECRET` variable, the portal's address, and the seed of
[the control plane](control-plane.md). `control-plane-migrate` runs from the
control plane's image, `metering-migrate` from metering's. It refuses to
overwrite an existing `.env`, because the database and the broker keep the
passwords they were first started with; to start over, remove the volumes
and the file with `docker compose down -v && rm .env`.

Check it: every line but the two `GATEWAY_ADDITIONAL_` ones has a value.

```bash
grep -c '=.' .env      # prints 49
```

Start, then check:

```bash
docker compose up -d
docker compose ps --format '{{.Service}} {{.State}}'
```

```text
control-plane running
e-invoicing running
echo running
gateway running
keycloak running
metering running
portal running
postgres running
rabbitmq running
registry running
valkey running
```

The compose file runs one gateway, on the host port `GATEWAY_HOST_PORT` in
`.env`, `5100` as `create-env.sh` writes it; it stays the same across
restarts, so a reverse proxy can point at it. To run more replicas, see
[scaling out the gateway](reverse-proxy.md#scaling-out-the-gateway).
Keycloak publishes `8080`, so a client on the host gets its token there, and
its management port, chosen by Docker. Get a token for `local-client`, then
call Echo through the gateway. Until Echo has registered
and the gateway has read its routes, a few seconds after the start, the call
is answered with `404`:

```bash
secret="$(sed -n 's/^LOCAL_CLIENT_SECRET=//p' .env)"
token="$(curl -s \
  -d grant_type=client_credentials \
  -d client_id=local-client \
  -d "client_secret=${secret}" \
  -d scope=echo.invoke \
  http://localhost:8080/realms/homeport/protocol/openid-connect/token \
  | sed -n 's/.*"access_token":"\([^"]*\)".*/\1/p')"
curl -s -X POST -H "Authorization: Bearer ${token}" \
  -H 'Content-Type: application/json' \
  -d '{"hello":"Homeport"}' http://localhost:5100/modules/echo/v1/echo
```

```json
{"hello":"Homeport"}
```

The portal publishes a plain HTTP port and refuses to sign in over it: put
a reverse proxy that terminates TLS in front of it, as
[the admin portal](admin-portal.md#in-the-apphost-and-the-compose-file)
describes. Every other service is reachable only on the compose network. The token is
valid for five minutes; get a new one after that. Stop and remove
everything with:

```bash
docker compose down
```

The data of PostgreSQL, RabbitMQ and Valkey stays in the named volumes
`postgres-data`, `rabbitmq-data` and `valkey-data`, and the portal's data
protection keys in `portal-data`, so the next `docker compose up -d` starts
on them and you stay signed in to the portal. `docker compose down -v`
removes them too.

After pulling changes to a service or a module, rebuild its image
before starting. When `.env.example` gains a variable after an update, add it to
`.env` as `create-env.sh` would before starting.

## Smart App Control

On Windows 11, Smart App Control blocks every DLL that is neither signed nor
known to Microsoft, and a build of Homeport loads several, its own included.
A service then fails at start, or a test project finds no tests, with:

```text
System.IO.FileLoadException: Could not load file or assembly '…\Npgsql.OpenTelemetry.dll'.
Eine Anwendungssteuerungsrichtlinie hat diese Datei blockiert. (0x800711C7)
```

In English the message reads "An Application Control policy has blocked this
file". Check whether Smart App Control is on, in PowerShell:

```powershell
Get-ItemPropertyValue 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' VerifiedAndReputablePolicyState
```

`1` means it is on, `2` that it only evaluates, `0` that it is off. While it
evaluates, Windows may switch it on by itself. The block is logged in the
event log `Microsoft-Windows-CodeIntegrity/Operational` with the ids `3033`
and `3077`, naming the DLL.

Smart App Control knows no exception for a file or a folder: on a machine
that builds Homeport it has to be off. Switch it off under Windows Security →
App & browser control → Smart App Control settings. Since the cumulative
update KB5083769 of April 2026 it can be switched on again in the same place,
although the dialog may still warn that only a reinstall can; on older builds
the warning holds. Another application control policy, such as one your
organisation sets through WDAC, needs an exception from whoever manages it.
