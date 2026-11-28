#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
: "${GHOSTOR_WINSDK:?Set GHOSTOR_WINSDK to your xwin splat directory}"
: "${WINEPREFIX:?Set WINEPREFIX to an initialized, dedicated Wine prefix with Wine Mono}"
cmake -S Source/Mod -B build/windows -G Ninja \
  -DCMAKE_TOOLCHAIN_FILE="$PWD/tools/windows-clang.cmake" \
  -DCMAKE_BUILD_TYPE=Release -DCMAKE_CROSSCOMPILING_EMULATOR=wine
cmake --build build/windows --parallel 4
ctest --test-dir build/windows --output-on-failure --timeout 45
mkdir -p dist
cp build/windows/GhostorClient.dll dist/
python3 tools/stamp-dll.py
wine 'C:\windows\mono\mono-2.0\lib\mono\4.5\mcs.exe' -sdk:4.8 \
  -target:winexe -platform:x64 -optimize+ -r:System.Windows.Forms -r:System.Drawing \
  "-out:$(winepath -w "$PWD/dist/Ghostor.exe")" \
  "$(winepath -w "$PWD/Source/Injector/Ghostor.cs")"
wine 'C:\windows\mono\mono-2.0\lib\mono\4.5\mcs.exe' -sdk:4.8 \
  -target:exe -main:InjectorSecurityTests -platform:x64 -optimize+ -r:System.Windows.Forms -r:System.Drawing \
  "-out:$(winepath -w "$PWD/build/windows/InjectorSecurityTests.exe")" \
  "$(winepath -w "$PWD/Source/Injector/Ghostor.cs")" \
  "$(winepath -w "$PWD/Source/Injector/SecurityTests.cs")"
wine build/windows/InjectorSecurityTests.exe
(cd dist && sha256sum Ghostor.exe GhostorClient.dll > SHA256SUMS.txt)
