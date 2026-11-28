# Ghostor Client — experimental Windows x64 build

Fork of [jb1384/Pegasus-Client-MCBE](https://github.com/jb1384/Pegasus-Client-MCBE), commit `6a1780e1d28f5ade8f31dd7ea03d204897e39359`. Original author credits remain with upstream. Rebranded launcher, in-game splash, legacy menu title and log directory; built from source on Linux for Windows.

**This is not a completed latest-version port. AutoTotem is not functional in-game.** Its tested sequence controller is included, but the native adapter is missing and the menu entry is unavailable. Do not rely on it to protect a player.

## Install on Windows

Download [GhostorSetup.exe](dist/GhostorSetup.exe?raw=true) and run it. Requires Windows x64 and .NET Framework 4.8 or newer. The installer does not require administrator access and does not download dependencies.

- Installs `Ghostor.exe` and `GhostorClient.dll` together in `%LOCALAPPDATA%\Programs\Ghostor Client`.
- Adds **Ghostor Client** to your Start menu/app list.
- Adds an uninstall entry in Windows Settings → Apps.
- Checks the bundled DLL hash before registering the installation.

Close Ghostor and Minecraft before installing an update or uninstalling. Run the installer again to reinstall. Uninstall removes only Ghostor's known application files; user-added files and logs are preserved. Ghostor finds its DLL beside its executable regardless of the shortcut's working directory. The launcher grants packaged Minecraft read/execute access to that directory and DLL when loading.

This installer does not change the game-version or AutoTotem limitations below. The installer and launcher are unsigned.

## Downloads

Download the [Windows x64 package](dist/GhostorClient-Windows-x64-experimental.zip?raw=true) and extract it before running. Individual files: [Ghostor.exe](dist/Ghostor.exe?raw=true), [GhostorClient.dll](dist/GhostorClient.dll?raw=true), and [SHA-256 checksums](dist/SHA256SUMS.txt).

The source is in [`Source/Mod`](Source/Mod) and [`Source/Injector`](Source/Injector). Build instructions are in [BUILDING.md](BUILDING.md). This is an experimental build, not a completed latest-version client.

## Validation

The latest rebuild passed all 17 Windows C++ tests under Wine, the launcher security regression tests, and the disposable-process DLL loading self-test. ClamAV reported zero infected files across 99 scanned files. These checks do not certify malware absence or in-game compatibility. See the [security review](docs/security-review.md) and [test results](docs/validation/security-windows-tests.txt).

## Windows files

Keep `dist/Ghostor.exe` and `dist/GhostorClient.dll` together. The launcher requires Windows x64 and .NET Framework 4.8. The rebuilt DLL statically links the release C++ runtime; it does not need upstream's debug runtime DLLs. The EXE pins this DLL's SHA-256 and holds a read-only file handle during loading. Duplicate Ghostor DLLs are rejected even from a different folder. No upstream prebuilt binaries are included in `dist`.

Start Minecraft, open Ghostor.exe, select the session and load. The launcher rejects executables that do not match upstream's PE timestamp `0x6A8378BA` and image size `0x12888000` (upstream's 1.26.4501.0 layout). The DLL also checks its host before initializing, so unsupported hosts remain inert when using another injector. Matching those fields is a compatibility precondition, not proof of gameplay correctness. Press Tab for the client menu on a supported build. Restart Minecraft before reinjection.

## AutoTotem status

Implemented sequence: observe empty offhand during gameplay → open inventory → find a positively identified totem → move cursor to verified slot coordinates → wait for cursor arrival → shift-click once → confirm a totem in offhand → close inventory. No totem closes the inventory without clicking. Unknown state, changed slot/layout/session, focus loss, user intervention, failed dispatch or timeout stop the sequence.

`AutoTotemPort` still needs a real version-specific implementation for offhand state, screen identity, totem lookup, slot coordinates, and input dispatch. Shift-click routing into the offhand must also be verified on the intended Bedrock inventory screen. The controller's mock observations are not game testing. Existing upstream inventory code only reads normal inventory slots; it does not supply these missing interfaces. No coordinates or offhand memory offsets have been invented.

## Current-version limitation

As checked on 2026-11-28, Mojang's [release index](https://feedback.minecraft.net/hc/en-us/sections/360001186971-Release-Changelogs) documents releases newer than upstream, including [26.63 for Windows](https://feedback.minecraft.net/hc/en-us/articles/50306516691853-Minecraft-Bedrock-Edition-26-63-Hotfix-Changelog). Mojang's [issue tracker](https://bugs.mojang.com/browse/MCPE-244583) also identifies Windows 26.65. These sources do not provide replacement memory addresses. The exact latest installed Windows executable is not available here; compatibility with it is not established. Updating requires that executable's layout analysis plus runtime validation.

See [BUILDING.md](BUILDING.md) and [docs/security-review.md](docs/security-review.md) for build and audit details.
