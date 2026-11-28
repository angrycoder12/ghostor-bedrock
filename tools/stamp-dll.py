from pathlib import Path
import hashlib
import re
root = Path(__file__).resolve().parent.parent
source = root / 'Source/Injector/Ghostor.cs'
digest = hashlib.sha256((root / 'dist/GhostorClient.dll').read_bytes()).hexdigest().upper()
text, count = re.subn(r'ExpectedHash = "[A-F0-9]{64}"', f'ExpectedHash = "{digest}"', source.read_text())
if count != 1:
    raise RuntimeError('Expected exactly one pinned DLL hash')
source.write_text(text)
