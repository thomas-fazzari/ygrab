// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Api;
using YGrab.Server.Api.Modules.Auth;
using YGrab.Server.Api.Modules.Diagnostics;
using YGrab.Server.Configuration;
using YGrab.Server.Features;
using YGrab.Server.Infrastructure;
using YGrab.Server.Infrastructure.Integrations.Python;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Configuration.AddYGrabConfiguration();
builder.Services.AddYGrabFeatures();
builder.Services.AddYGrabInfrastructure();
builder.Services.AddYGrabPython(builder.Configuration);
builder.Services.AddYGrabAuth();
builder.Services.AddYGrabEndpoints();
builder.Services.AddYGrabDiagnostics();
builder.Services.AddYGrabTelemetry(builder.Configuration);

var app = builder.Build();

app.UseYGrabHttp();
app.UseYGrabAuth();
app.MapYGrabEndpoints();

await app.RunAsync();
