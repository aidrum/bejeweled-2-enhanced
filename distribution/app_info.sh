# Shared by the build scripts and the Build workflow (sourced, not run). Run from the repository root.
#
#   port_version   prints the port's version: Directory.Build.props <Version>, plus VERSION_SUFFIX when
#                  set. CI sets it to ".<run number>" for automatic builds, so each one has a new version
#                  (0.1.0.17 for build 17) for iOS clients; a version tag build leaves it empty.
#                  Android's displayed version uses `VERSION_SUFFIX= port_version` to keep <Version>
#                  unchanged, while its separate versionCode increments with each build.
#
# Also sets APP_NAME (display name), EXE (executable / file name prefix), APP_ID (bundle / application
# id) and VERSION (port_version). Bejeweled2 is one universal app: there are no editions.

port_version() {
  local base
  base="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props | head -n1)"
  echo "$base${VERSION_SUFFIX:-}"
}

APP_NAME="Bejeweled 2"
EXE="Bejeweled2"
APP_ID="com.aidrum.bejeweled2"
VERSION="$(port_version)"
