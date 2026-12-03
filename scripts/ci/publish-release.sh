#!/usr/bin/env bash
# Publishes the GitHub release of a tag with the CLI binaries of artifacts/release, the Compose bundle and their checksums.
# The notes come from git-cliff, followed by the image of the release
set -euo pipefail

tag="$1"
image="$2"
version="${tag#v}"
notes="$(mktemp)"
compose="$(mktemp -d)/ygrab"

aspire publish --apphost apps/server/aspire/YGrab.AppHost.csproj --output-path "$compose" --non-interactive --nologo
# grep fails the release when aspire no longer writes the key
sed -i "s|^YGRAB_IMAGE=.*|YGRAB_IMAGE=$image:$version|" "$compose/.env"
grep -qx "YGRAB_IMAGE=$image:$version" "$compose/.env"
# Compose reads compose.yaml before docker-compose.yaml
mv "$compose/docker-compose.yaml" "$compose/compose.yaml"
tar -C "$compose/.." -czf artifacts/release/ygrab-compose.tar.gz ygrab

(cd artifacts/release && sha256sum ygrab-* >SHA256SUMS)
{
  git cliff --current --strip all
  printf '\nImage: %s\n' "\`$image:$version\`"
} >"$notes"
gh release create "$tag" artifacts/release/* --verify-tag --title "$tag" --notes-file "$notes"
