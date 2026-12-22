param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
New-Item -ItemType Directory -Force work | Out-Null
try {
    $package = 'work/sdk.zip'
    $expected = '7DC674587605F02B0B22266071834DD6E23EFAEED0D615C2A7F1C2601C18698D'
    if (!(Test-Path $package)) {
        Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.contracts/10.0.19041.1/microsoft.windows.sdk.contracts.10.0.19041.1.nupkg' -OutFile $package
    }
    if ((Get-FileHash $package -Algorithm SHA256).Hash -ne $expected) { throw 'SDK checksum mismatch' }
    Expand-Archive $package work/sdk -Force
    New-Item -ItemType Directory -Force outputs | Out-Null
    & ./Compile.ps1
    if ($LASTEXITCODE) { throw 'Build failed' }
    if ($Test) {
        & ./test.ps1
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        & ./work/Test.exe
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
    (Get-FileHash outputs/Pulse.exe).Hash + '  Pulse.exe' | Set-Content outputs/SHA256SUMS.txt -Encoding ascii
} finally {
    Pop-Location
}


