// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Options;
using YGrab.Server.Api.Common.Proxy;
using YGrab.Server.Api.Modules.Auth;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Integration.Api;

public sealed class HostConfigurationTests
{
    [Fact]
    public async Task The_host_refuses_to_start_with_an_unknown_key_or_an_invalid_proxy_network()
    {
        await using var factory = new HostFactory();
        await using var unknownKey = factory.WithWebHostBuilder(builder =>
            builder.UseSetting($"{AuthOptions.SECTION_NAME}:Unknown", "value")
        );
        await using var invalidNetwork = factory.WithWebHostBuilder(builder =>
            builder.UseSetting(
                $"{ProxyOptions.SECTION_NAME}:{nameof(ProxyOptions.TrustedNetworks)}",
                "not-a-network"
            )
        );

        FluentActions
            .Invoking(() => unknownKey.CreateClient())
            .Should()
            .Throw<InvalidOperationException>();
        FluentActions
            .Invoking(() => invalidNetwork.CreateClient())
            .Should()
            .Throw<OptionsValidationException>();
    }
}
