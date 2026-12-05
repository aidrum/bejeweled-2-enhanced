#!/usr/bin/env bash
# Reproducible source version; native binaries remain generated, outside Git.
set -euo pipefail
cd "$(dirname "$0")/.."
platform="${1:?Use android or ios}"
version='0.8.10'
archive="$PWD/.re/downloads/libopenmpt-$version.makefile.tar.gz"
source_root="$PWD/.re/native-source/$platform"
source_dir="$source_root/libopenmpt-$version+release"
mkdir -p "$(dirname "$archive")" "$source_root"
if [ ! -f "$archive" ]; then
  curl --fail --location --retry 3 "https://lib.openmpt.org/files/libopenmpt/src/libopenmpt-$version+release.makefile.tar.gz" -o "$archive"
fi
python3 - "$archive" <<'PY'
import hashlib, pathlib, sys
actual = hashlib.sha256(pathlib.Path(sys.argv[1]).read_bytes()).hexdigest()
assert actual == '95073a10d33d0ed4352f41b68edccb9636002d2626f9fd2e00b191fcaabdd876', 'libopenmpt archive checksum mismatch'
PY
if [ ! -d "$source_dir" ]; then tar -xzf "$archive" -C "$source_root"; fi
case "$platform" in
  android)
    : "${ANDROID_NDK_HOME:?Set ANDROID_NDK_HOME to an installed Android NDK}"
    cp "$source_dir/build/android_ndk/Android.mk" "$source_dir/Android.mk"
    cp "$source_dir/build/android_ndk/Application.mk" "$source_dir/Application.mk"
    "$ANDROID_NDK_HOME/ndk-build" "NDK_PROJECT_PATH=$source_dir" "APP_BUILD_SCRIPT=$source_dir/Android.mk" \
      "NDK_APPLICATION_MK=$source_dir/Application.mk" 'APP_ABI=armeabi-v7a arm64-v8a x86_64' \
      APP_PLATFORM=android-23 APP_STL=c++_static APP_SUPPORT_FLEXIBLE_PAGE_SIZES=true -j4
    for abi in armeabi-v7a arm64-v8a x86_64; do
      mkdir -p ".re/native-music/android/$abi"
      cp "$source_dir/libs/$abi/libopenmpt.so" ".re/native-music/android/$abi/"
    done
    ;;
  ios)
    sdk="$(xcrun --sdk iphoneos --show-sdk-path)"
    target="-target arm64-apple-ios15.0 -isysroot $sdk"
    # No host Homebrew libraries: optional codecs use the bundled fallbacks.
    # The game's existing IT music and decoded Blitz IT suite stay unchanged.
    make -C "$source_dir" -j4 CONFIG=clang \
      "CC=$(xcrun --sdk iphoneos --find clang) $target" \
      "CXX=$(xcrun --sdk iphoneos --find clang++) $target" \
      "AR=$(xcrun --sdk iphoneos --find ar)" PKG_CONFIG=false \
      STDCXX=c++17 STDC=c18 STATIC_LIB=1 SHARED_LIB=0 EXAMPLES=0 OPENMPT123=0 TEST=0 \
      NO_ZLIB=1 NO_MPG123=1 NO_OGG=1 NO_VORBIS=1 NO_VORBISFILE=1 \
      NO_PORTAUDIO=1 NO_PORTAUDIOCPP=1 NO_PULSEAUDIO=1 NO_SDL2=1 NO_FLAC=1 NO_SNDFILE=1 \
      bin/libopenmpt.a
    mkdir -p .re/native-music/ios-arm64
    cp "$source_dir/bin/libopenmpt.a" .re/native-music/ios-arm64/
    xcrun lipo .re/native-music/ios-arm64/libopenmpt.a -verify_arch arm64
    ;;
  *) echo 'Use android or ios' >&2; exit 2 ;;
esac
