// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Serialization;
using YGrab.Contracts;
using YGrab.Contracts.Jobs;

namespace YGrab.Server.Api.Common.Serialization;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApiJson() =>
            services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
    }

    // Options of a source-generated context do not apply through the resolver chain
    private static void ConfigureJson(JsonSerializerOptions json)
    {
        json.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
        json.TypeInfoResolverChain.Insert(1, HostJsonContext.Default);
        json.RespectNullableAnnotations = true;
        json.RespectRequiredConstructorParameters = true;
        json.Converters.Add(new JsonStringEnumConverter<JobModeCode>(allowIntegerValues: false));
        json.Converters.Add(
            new JsonStringEnumConverter<VideoQualityCode>(allowIntegerValues: false)
        );
    }
}
