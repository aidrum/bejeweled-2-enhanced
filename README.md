<p align="center">
  <img alt="Bejeweled 2 Enhanced logo" src="./logo.png" width="350"/>
</p>

# Bejeweled 2 Enhanced

By aidrum

Bejeweled 2 Enhanced is a Bejeweled 2 iOS decompilation ported to MonoGame, available for Android and iOS. It features all the game modes, including Puzzle, the secret modes, Original mode and Blitz!

This project is intended for both PC and mobile, although most UIs are made with phones in mind (except the landscape gameplay mode).

## How was this made?

Using [Bejeweled2Live](https://github.com/ariidesu/Bejeweled2Live) as a reference and [Peggle Enhanced's](https://github.com/aidrum/peggle-enhanced) SexyAppFramework, which used [PlantsVsZombies.NET](https://github.com/Mewnojs/PlantsVsZombies.NET) by Mewnojs and [Bejeweled Plus](https://github.com/ariidesu/BejeweledPlus) by ariidesu as a base. The Objective C iOS code was decompiled with Ghidra, migrated to C# and fixed/expanded from there. This is a fully native port, there are no weird emulation layers here. The PC version was also decompiled with Ghidra to port the missing features.

While it's vibecoded, it has been tested properly and all modes are playable. Please let me know if you encounter any bugs or inconsistencies.

## Why was this made?

This was made due to the original Android version of Bejeweled 2 not working properly on modern devices, having weird audio issues or even not being installable on certain devices, and more importantly, the mobile version of Bejeweled 2 was missing a lot of game modes from the PC version. Essentially, we wanted to make Bejeweled 2 more accessible for modern phones.

## Download

The latest release for each platform. Newer automatic builds are on the [Releases](../../releases) page as pre-releases.

| Platform | Link | Notes |
|---|---|---|
| Android | [Download](../../releases/latest/download/Bejeweled2-android.apk) | Android 6.0 or later. |
| iOS / iPadOS | [Download](../../releases/latest/download/Bejeweled2-unsigned.ipa) | iOS 15 or later. Install with AltStore, SideStore, Sideloadly or TrollStore, or add the [AltStore / SideStore source](https://aidrum.github.io/bejeweled-2-enhanced/ios/) to get updates. |

Also check out the sibling projects: [Peggle Enhanced](https://github.com/aidrum/peggle-enhanced/) and [Bookworm Enhanced](https://github.com/aidrum/bookworm-enhanced/)!

## FAQ

- **Will this get any more updates?**

  If I think of cool stuff to add, likely. If I have to fix bugs, definitely.

- **Will any other PopCap Games get the same treatment?**

We already did Peggle and Bookworm, we'll probably not do more. Most other PopCap Games already have great ways to play them on modern mobile devices. Check More Games in-game to see some of them!
  
- **What devices are supported?**

  Any Android device with an armv7, arm64 or x64 processor running Android 6.0 or later.

- **What devices was this tested on?**

  - Redmi Note 13 Pro 5G (Android 13): Great performance.
  - Huawei MediaPad T3 10 (Android 7): TO BE TESTED
  - Samsung Galaxy J2 Prime (Android 6): TO BE TESTED

- **Was AI used to generate graphics or music?**

  Nope. AI was purely used for the game code. Graphical edits, app icon remakes and music additions were all done manually. This readme was written by hand too (editing from Peggle Enhanced's).

- **Why was AI used for the code?**

  We do not have the time or resources needed to do a full analysis of the iOS code manually. We playtested it for a while, even comparing it with real hardware to ensure the game was working right/accurately. (Compared to iPhone 4S)

- **Why are there no Windows, MacOS or Linux builds?**

  Unlike Peggle and Bookworm which, while made for mobile are passable on PC, Bejeweled 2's UI is heavily targeted towards mobile devices. It does not feel well to play on PC and does not bring any advantages over the official game, so it's recommended to play it officially on PC (with the [widescreen mod](https://drive.google.com/file/d/1sgQCg5cyicXMy9TpKri_ZyUykJn3v9Rj/edit) if you prefer).