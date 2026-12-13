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
    public const string Postgres = "postgres:18.7-alpine@sha256:160c9d77c84f677c94b26bd4756374f9e5a482a2d225b727776e4d8ad864bf58";

    public const string RabbitMq = "rabbitmq:4.4-alpine@sha256:b88d9adc356e6b754d0e22610752aec36b9f79f472ed3bdc6b99fc7e898dca1b";

    public const string Valkey = "valkey/valkey:9.2-alpine@sha256:ae04a5023e8dcdcf6aee74542ca38e1e55769bad888e7b2fb99c232b6a63b21a";
}
