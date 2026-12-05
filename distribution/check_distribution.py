#!/usr/bin/env python3
"""Offline checks for versioned feed generation and install/package metadata."""
import importlib.util
import json
from pathlib import Path
import plistlib
import struct
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location("make_source", ROOT / "distribution/altstore/make_source.py")
feed = importlib.util.module_from_spec(spec)
spec.loader.exec_module(feed)


def release(build, version, *, draft=False, asset="Bejeweled2-unsigned.ipa", notes="", marker=True):
    return {
        "draft": draft,
        "published_at": "2026-12-05T12:00:00Z",
        "body": (f"<!-- bejeweled2-build version={version} build={build} -->\n" if marker else "") + notes,
        "assets": [{"name": asset, "size": 123456, "browser_download_url": f"https://github.com/aidrum/bejeweled-2-enhanced/releases/download/test{build}/{asset}"}],
    }


def main():
    project = ET.parse(ROOT / "Bejeweled2.iOS/Bejeweled2.iOS.csproj").getroot()
    assert project.findtext(".//ApplicationId") == "com.aidrum.bejeweled2"
    assert project.findtext(".//ApplicationTitle") == "Bejeweled 2"
    assert project.findtext(".//SupportedOSPlatformVersion") == feed.MIN_OS_VERSION == "15.0"
    assert project.findtext(".//TargetFramework") == "net10.0-ios26.0"
    native = project.find(".//NativeReference")
    assert native.findtext("Kind") == "Static" and native.findtext("ForceLoad") == "true"
    assert "AudioToolbox" in native.findtext("Frameworks")
    assert project.find(".//ProjectReference").get("AdditionalProperties") == "BejeweledPlatform=iOS"
    assert project.findtext(".//JsonSerializerIsReflectionEnabledByDefault") == "true"
    with (ROOT / "Bejeweled2.iOS/Info.plist").open("rb") as stream:
        info = plistlib.load(stream)
    assert info["UIDeviceFamily"] == [1, 2]
    assert len(info["UISupportedInterfaceOrientations"]) == 4
    assert len(info["UISupportedInterfaceOrientations~ipad"]) == 4
    assert info["UIStatusBarHidden"] and info["UIRequiresFullScreen"]
    assert info["UIFileSharingEnabled"] and "UILaunchScreen" in info
    icon = ROOT / feed.APPS[0]["icon"]
    data = icon.read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    assert struct.unpack(">II", data[16:24]) == (1024, 1024)
    assert data[25] == 2, "iOS icon must be opaque RGB"
    assert (icon.parent / "Contents.json").is_file()

    samples = [
        release(12, "1.0.0.12", notes="Stable notes **kept**"),
        release(12, "1.0.0.12", notes="Duplicate copied prerelease"),
        release(15, "1.0.0.15", draft=True),
        release(14, "1.0.0.14", asset="Bejeweled2-android.apk"),
        release(13, "1.0.0.13", marker=False),
        release(11, "1.0.0.11", notes="Older build"),
    ]
    with tempfile.TemporaryDirectory() as temporary:
        directory = Path(temporary)
        for releases in ([], samples):
            source = feed.build_site("aidrum/bejeweled-2-enhanced", releases, directory)
            assert source == json.loads((directory / "apps.json").read_text(encoding="utf-8"))
            assert source["tintColor"] == "9D4EDD"
            app = source["apps"][0]
            assert app["name"] == "Bejeweled 2"
            assert app["bundleIdentifier"] == "com.aidrum.bejeweled2"
            assert app["tintColor"] == source["tintColor"]
            assert app["iconURL"] == "https://aidrum.github.io/bejeweled-2-enhanced/ios/icon.png"
            assert (directory / "icon.png").read_bytes() == data
            page = (directory / "index.html").read_text(encoding="utf-8")
            assert "altstore://source?url=" in page and "sidestore://source?url=" in page
            assert "#9D4EDD" in page and "$tint" not in page
            assert "Bookworm" not in page and "Bookworm" not in json.dumps(source)
            if releases:
                assert [v["buildVersion"] for v in app["versions"]] == ["12", "11"]
                assert app["version"] == "1.0.0.12"
                assert app["downloadURL"] == app["versions"][0]["downloadURL"]
                assert app["versions"][0]["localizedDescription"] == "Stable notes kept"
                assert "<!--" not in app["versionDescription"]
            else:
                assert app["versions"] == [] and "No build yet." in page
        paginated = directory / "releases.json"
        paginated.write_text(json.dumps([samples[:2], samples[2:]]), encoding="utf-8")
        assert feed.load_releases(paginated) == samples
        long_history = [release(i, f"1.0.0.{i}") for i in range(1, 25)]
        versions = feed.app_versions(feed.APPS[0], long_history)
        assert len(versions) == 15 and versions[0]["buildVersion"] == "24"
    print("PASS iOS bundle/icon/orientation/native metadata; purple feed/page; empty, paginated, draft, missing-IPA and copied-release histories.")


if __name__ == "__main__":
    main()
