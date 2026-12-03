// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

var builder = DistributedApplication.CreateBuilder(args);
var isPublishMode = builder.ExecutionContext.IsPublishMode;

builder
    .AddDockerComposeEnvironment("compose")
    .WithDashboard(enabled: false)
    .ConfigureComposeFile(file => file.Name = "ygrab");

var host = builder
    .AddDotnetProject("ygrab", "../src/YGrab.Host/YGrab.Host.csproj", options =>
        // The dev profile turns the auth off
        options.ExcludeLaunchProfile = isPublishMode
    )
    // The host trusts X-Forwarded-* only from Proxy:TrustedNetworks
    .DisableForwardedHeaders()
    // Only the Dockerfile adds Python, yt-dlp, deno and ffmpeg to the image
    .PublishAsDockerFile(container =>
        container.WithDockerfile("../../..").WithVolume("data", "/data")
    )
    .PublishAsDockerComposeService(
        (_, service) =>
        {
            service.Restart = "unless-stopped";
            // We write to /data, /tmp and /home/app only
            service.ReadOnly = true;
            service.Tmpfs = ["/tmp", "/home/app:uid=1654,gid=1654"];
            service.CapDrop = ["ALL"];
            service.SecurityOpt = ["no-new-privileges:true"];
            // Only the reverse proxy on this machine can reach the port
            service.Ports = ["127.0.0.1:8080:8080"];
        }
    );

if (isPublishMode)
{
    host.WithHttpEndpoint(targetPort: 8080, isProxied: false);
}
else
{
    host.WithHttpHealthCheck("/api/health");

    builder
        .AddViteApp("web", "../../web")
        .WithBun(installArgs: ["--frozen-lockfile"])
        .WithEnvironment("YGRAB_HOST_URL", host.GetEndpoint("http"))
        .WaitFor(host);
}

await builder.Build().RunAsync(CancellationToken.None);
