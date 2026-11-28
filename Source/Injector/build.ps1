$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$dll = Join-Path $root 'dist\GhostorClient.dll'
if (-not (Test-Path $dll)) { throw 'Build the DLL and copy it to dist\GhostorClient.dll first.' }
$hash = (Get-FileHash $dll -Algorithm SHA256).Hash
$source = Join-Path $PSScriptRoot 'Ghostor.cs'
$text = [IO.File]::ReadAllText($source)
$text = [regex]::Replace($text, 'ExpectedHash = "[A-F0-9]{64}"', ('ExpectedHash = "' + $hash + '"'))
[IO.File]::WriteAllText($source, $text)
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $root 'dist\Ghostor.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /debug- /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$output" $source
if ($LASTEXITCODE -ne 0) { throw 'Injector compilation failed.' }
