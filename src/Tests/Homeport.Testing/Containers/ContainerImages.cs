// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Homeport.Testing.Containers;

/// <summary>
/// The third-party images the tests start, each with the <c>tag@digest</c>
/// the AppHost pins for it, so the tests run against the image an operator
/// runs. A digest update in the AppHost is copied here in the same pull
/// request.
/// </summary>
public static class ContainerImages
{
    public const string Postgres = "postgres:18.7-alpine@sha256:5a7b763f3942d5a6fb42d1d966db8b86de69dfb6ebe7a95670231bc110622a9d";

    public const string RabbitMq = "rabbitmq:4.4-alpine@sha256:b88d9adc356e6b754d0e22610752aec36b9f79f472ed3bdc6b99fc7e898dca1b";

    public const string Valkey = "valkey/valkey:9.2-alpine@sha256:63acba13b60aa26caba528dd1db935fc635607daf043cd49f76162187059784c";
}
