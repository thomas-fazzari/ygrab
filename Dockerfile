# syntax=docker/dockerfile:1

# The SDK version of global.json. With another patch, the implicit ILLink.Tasks
# reference no longer matches the lock files and the locked restore fails
ARG DOTNET_SDK

# The .NET and web builds run on the build platform and give the same output for every target
FROM --platform=$BUILDPLATFORM ghcr.io/jdx/mise:2026.11.8 AS mise-build
FROM ghcr.io/jdx/mise:2026.11.8 AS mise

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS web
COPY --from=mise-build /usr/local/bin/mise /usr/local/bin/mise
WORKDIR /src
COPY mise.toml mise.lock ./
RUN mise trust && mise install --locked bun
COPY apps/web/package.json apps/web/bun.lock apps/web/bunfig.toml apps/web/
RUN mise exec -- bun install --frozen-lockfile --cwd apps/web
COPY apps/web/ apps/web/
# The web app marks this version as current in the release notes
ARG VERSION=unreleased
RUN VITE_VERSION="$VERSION" mise exec -- bun run --cwd apps/web build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_SDK} AS publish
WORKDIR /src
COPY . .
COPY --from=web /src/apps/server/src/YGrab.Server/wwwroot apps/server/src/YGrab.Server/wwwroot
RUN --mount=type=cache,target=/root/.nuget/packages \
  dotnet publish apps/server/src/YGrab.Server --configuration Release --output /app -p:RestoreLockedMode=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS tools
RUN apt-get update \
  && apt-get install --yes --no-install-recommends llvm \
  && rm -rf /var/lib/apt/lists/*
COPY --from=mise /usr/local/bin/mise /usr/local/bin/mise
WORKDIR /src
COPY mise.toml mise.lock ./
RUN mise trust && mise install --locked deno uv yt-dlp \
  && mkdir /opt/tools \
  && cp "$(mise which deno)" /opt/tools/ \
  && cp -r "$(mise where yt-dlp)" /opt/tools/yt-dlp
COPY apps/server/Directory.Packages.props apps/server/src/YGrab.Server/Infrastructure/Integrations/Python/DependencyInjection.cs ./
COPY apps/server/src/YGrab.Server/Python/requirements.txt ./
# Stages the Python that the host expects, so it finds it and downloads nothing
# CSnakes.Stage targets an older .NET, hence the roll forward
ENV CSNAKES_REDIST_CACHE=/opt/python
RUN csnakes="$(sed -n 's/.*"CSnakes.Runtime" Version="\(.*\)".*/\1/p' Directory.Packages.props)" \
  && python="$(sed -n 's/.*PYTHON_VERSION = "\(.*\)";/\1/p' DependencyInjection.cs)" \
  && dotnet tool install CSnakes.Stage --version "$csnakes" --tool-path /usr/local/bin \
  && DOTNET_ROLL_FORWARD=Major setup-python --python "$python" --venv /opt/python/venv \
  && cp "$(mise which uv)" /opt/python/venv/bin/ \
  && VIRTUAL_ENV=/opt/python/venv /opt/python/venv/bin/uv pip install \
  --no-cache --compile-bytecode --requirements requirements.txt
# We use llvm-strip because GNU strip breaks the x64 python executable and eu-strip skips the arm64 one
RUN rm -rf /opt/python/CSnakes/*/python/build /opt/python/CSnakes/*/python/install/lib/python*/test \
  && find /opt/python -name '*.a' -delete \
  && find /opt/python/CSnakes -type f -name '*.so*' -exec llvm-strip --strip-debug {} + \
  && llvm-strip --strip-debug /opt/python/CSnakes/*/python/install/bin/python3.[0-9][0-9]

FROM mcr.microsoft.com/dotnet/aspnet:11.0
COPY --from=mwader/static-ffmpeg:9.0.2-1 /ffmpeg /ffprobe /usr/local/bin/
COPY --from=tools /opt/tools/deno /usr/local/bin/
COPY --from=tools /opt/tools/yt-dlp /opt/yt-dlp
COPY --from=tools /opt/python /opt/python
COPY --from=publish /app /app
RUN mkdir /data && chown "$APP_UID:$APP_UID" /data && chmod 700 /data
ENV PATH=/opt/yt-dlp:$PATH \
  CSNAKES_REDIST_CACHE=/opt/python \
  DENO_NO_UPDATE_CHECK=1 \
  Python__VirtualEnvironment=/opt/python/venv \
  Storage__DataDirectory=/data
WORKDIR /app
USER $APP_UID
VOLUME /data
EXPOSE 8080
# The Python of the host checks the health, so the image needs no HTTP client
HEALTHCHECK CMD ["/opt/python/venv/bin/python", "-c", "import os, urllib.request; urllib.request.urlopen('http://127.0.0.1:' + os.environ['ASPNETCORE_HTTP_PORTS'] + '/api/health', timeout=5)"]
ENTRYPOINT ["dotnet", "YGrab.Server.dll"]
