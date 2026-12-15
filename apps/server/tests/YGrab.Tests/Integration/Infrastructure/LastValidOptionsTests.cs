// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YGrab.Server.Infrastructure.Configuration;

namespace YGrab.Tests.Integration.Infrastructure;

public sealed class LastValidOptionsTests
{
    [Fact]
    public void A_valid_reload_applies_and_an_invalid_one_keeps_the_previous_value()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Value", "1")])
            .Build();
        var services = new ServiceCollection();
        services.AddOptions<Setting>().Bind(configuration).Validate(setting => setting.Value > 0);
        using var provider = services.BuildServiceProvider();
        var options = new LastValidOptions<Setting>(
            provider.GetRequiredService<IOptionsMonitor<Setting>>(),
            NullLogger<LastValidOptions<Setting>>.Instance
        );

        configuration["Value"] = "2";
        configuration.Reload();
        var valid = options.Current.Value;
        configuration["Value"] = "0";

        FluentActions.Invoking(configuration.Reload).Should().Throw<AggregateException>();

        valid.Should().Be(2);
        options.Current.Value.Should().Be(2);
    }

    internal sealed class Setting
    {
        public int Value { get; set; }
    }
}
