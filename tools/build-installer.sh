#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
# Build the launcher/DLL first; NSIS embeds exactly these files.
"${MAKENSIS:-makensis}" Source/Installer/Ghostor.nsi
python3 tools/package-windows.py
