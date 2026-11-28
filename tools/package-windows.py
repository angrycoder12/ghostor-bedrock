"""Refresh Windows distribution docs, portable ZIP and checksums after building."""
from pathlib import Path
import hashlib
import re
import shutil
import zipfile
root = Path(__file__).resolve().parent.parent
dist = root / 'dist'
pinned = re.search(r'ExpectedHash = "([A-F0-9]{64})"', (root / 'Source/Injector/Ghostor.cs').read_text()).group(1)
assert hashlib.sha256((dist / 'GhostorClient.dll').read_bytes()).hexdigest().upper() == pinned
for name in ('README.md', 'BUILDING.md'):
    shutil.copyfile(root / name, dist / name)
shutil.copyfile(root / 'docs/security-review.md', dist / 'SECURITY-REVIEW.md')
files = ['Ghostor.exe', 'GhostorClient.dll', 'GhostorSetup.exe']
(dist / 'SHA256SUMS.txt').write_text(''.join(hashlib.sha256((dist / n).read_bytes()).hexdigest() + '  ' + n + '\n' for n in files))
with zipfile.ZipFile(dist / 'GhostorClient-Windows-x64-experimental.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
    for name in ('Ghostor.exe', 'GhostorClient.dll', 'README.md', 'BUILDING.md', 'SECURITY-REVIEW.md'):
        archive.write(dist / name, 'GhostorClient/' + name)
    archive.writestr('GhostorClient/SHA256SUMS.txt', ''.join(hashlib.sha256((dist / n).read_bytes()).hexdigest() + '  ' + n + '\n' for n in ('Ghostor.exe', 'GhostorClient.dll')))
    for path in (root / 'docs/validation').glob('*.txt'):
        archive.write(path, 'GhostorClient/validation/' + path.name)
