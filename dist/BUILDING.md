# Build Ghostor Client for Windows x64

## From Linux

Dependencies: CMake >=3.24, Ninja, clang-cl, lld-link, llvm-lib, llvm-rc, Python 3, Wine with Wine Mono, and Microsoft CRT/Windows SDK headers and libraries unpacked by xwin. The initial build used xwin 0.10.0 and clang 23.1.3. xwin downloads Microsoft packages; review their licenses when setting up your toolchain.

```sh
xwin --accept-license --cache-dir /tmp/ghostor-xwin-cache splat --output /tmp/ghostor-winsdk
mkdir -p /tmp/ghostor-wine
WINEPREFIX=/tmp/ghostor-wine wineboot -u
export GHOSTOR_WINSDK=/tmp/ghostor-winsdk
export WINEPREFIX=/tmp/ghostor-wine
export WINEDEBUG=-all
bash tools/build-linux.sh
```

The script builds Release Windows x64 binaries, runs tests under Wine with assertions enabled, copies the DLL to dist, updates the injector's pinned DLL hash, and compiles the .NET Framework 4.8 Windows launcher. It also runs the C# launcher security tests for file locking, hash rejection, handle cleanup and duplicate detection. Wine tests cannot establish Minecraft compatibility. Toolchain downloads are outside the repository and are not part of the distribution.

## From Windows

Install Visual Studio 2022 C++ tools, a Windows SDK, CMake, and .NET Framework 4.8.

```powershell
cmake -S Source/Mod -B build/windows-native -G 'Visual Studio 17 2022' -A x64
cmake --build build/windows-native --config Release
ctest --test-dir build/windows-native -C Release --output-on-failure
New-Item -ItemType Directory -Force dist
Copy-Item build/windows-native/Release/GhostorClient.dll dist/GhostorClient.dll
& ./Source/Injector/build.ps1
```

Only distribute matching `Ghostor.exe` and `GhostorClient.dll`. A rebuilt DLL changes the pinned hash and requires rebuilding the launcher. Do not copy the upstream prebuilt DLL into this package.

## Tests without Wine

```sh
g++ -std=c++20 -Wall -Wextra -Werror Source/Mod/tests/autototem_policy_test.cpp -o /tmp/ghostor-autototem-test
/tmp/ghostor-autototem-test
```

These tests validate the sequence and cancellation decisions only. The native AutoTotem adapter remains unimplemented.

## Installer

After rebuilding the launcher and DLL, install NSIS 3.x and run:

```sh
bash tools/build-installer.sh
```

For a compiler outside PATH, set `MAKENSIS` to its executable and `NSISDIR` to its resource directory. On Windows run `makensis Source/Installer/Ghostor.nsi`, then `python tools/package-windows.py`. The output is `dist/GhostorSetup.exe`. Rebuilding only the installer does not rebuild the launcher or DLL.

The installer source is `Source/Installer/Ghostor.nsi`. It uses current-user installation and uninstall registration, with no auto-start entry. `/S` runs installation/uninstallation silently; errors return a nonzero exit code. The install location is fixed to the current user's LocalAppData Programs directory.
