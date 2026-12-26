param([string]$Makensis = "makensis")
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet publish src/DeckKeyboard/DeckKeyboard.csproj -c Release -o dist/win-x64 -p:IncludeNativeLibrariesForSelfExtract=true "-p:PathMap=$PSScriptRoot=/_/DeckKeyboard"
    if ($LASTEXITCODE) { throw 'dotnet publish failed' }
    Copy-Item README.md,README.ru.md,THIRD-PARTY-NOTICES.md,LICENSE dist/win-x64
    Copy-Item licenses dist/win-x64 -Recurse -Force
    Copy-Item src/DeckKeyboard/DeckKeyboard.ico dist/win-x64
    Compress-Archive -Path dist/win-x64/* -DestinationPath dist/DeckKeyboard-3.0.0-beta-Portable.zip -Force
    & $Makensis /NOCD installer/Setup.nsi
    if ($LASTEXITCODE) { throw 'NSIS compilation failed' }
    Get-FileHash dist/win-x64/DeckKeyboard.exe,dist/DeckKeyboard-3.0.0-beta-Portable.zip,dist/DeckKeyboard-3.0.0-beta-Setup.exe |
        ForEach-Object { "$($_.Hash.ToLowerInvariant())  $(Split-Path $_.Path -Leaf)" } |
        Set-Content -Encoding ascii dist/SHA256SUMS.txt
} finally { Pop-Location }



