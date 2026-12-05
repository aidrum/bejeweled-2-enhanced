#!/usr/bin/env bash
# Requires macOS, Xcode and `dotnet workload install ios`.
set -euo pipefail
cd "$(dirname "$0")/.."
source distribution/app_info.sh
dotnet build Bejeweled2.iOS/Bejeweled2.iOS.csproj -c Release -r ios-arm64 \
  -p:BejeweledPlatform=iOS -p:ApplicationVersion="${BUILD_NUMBER:-1}" \
  -p:Version="$VERSION" -p:ApplicationDisplayVersion="$VERSION" \
  -p:EnableCodeSigning=false -p:CodesignRequireProvisioningProfile=false -p:BuildIpa=false \
  -p:ValidateXcodeVersion=false
app="$(find Bejeweled2.iOS/bin -type d -name Bejeweled2.app -path '*Release*ios-arm64*' -print -quit)"
if [ -z "$app" ]; then echo 'No device .app produced' >&2; exit 1; fi
python3 - "$app" "$APP_ID" "$VERSION" "${BUILD_NUMBER:-1}" <<'PY'
import pathlib, plistlib, sys
app = pathlib.Path(sys.argv[1])
with (app / 'Info.plist').open('rb') as stream:
    info = plistlib.load(stream)
for key, value in zip(('CFBundleIdentifier', 'CFBundleShortVersionString', 'CFBundleVersion'), sys.argv[2:]):
    assert str(info[key]) == value, (key, info[key], value)
for required in ('music/BeyondNetwork.it', 'music/pc-blitz/Bejeweled3_suite.it'):
    assert (app / 'Content' / required).is_file(), f'Missing {required}'
assert (app / 'Content/resources.xml').is_file()
PY
stage="$(mktemp -d "${TMPDIR:-/tmp}/bejeweled2-ipa.XXXXXX")"
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage/Payload" dist
cp -R "$app" "$stage/Payload/"
# Distribution is intentionally unsigned; the sideloading client signs it.
rm -rf "$stage/Payload/Bejeweled2.app/_CodeSignature"
rm -f "$stage/Payload/Bejeweled2.app/embedded.mobileprovision"
output="$PWD/dist/$EXE-unsigned.ipa"
rm -f "$output"
(cd "$stage" && zip -qry "$output" Payload)
ls -lh "$output"
