# SPDX-License-Identifier: GPL-2.0-or-later
param([string]$Archive)
$ErrorActionPreference = 'Stop'
$engine = Join-Path (Split-Path -Parent $PSScriptRoot) 'engine'
$exe = Join-Path $engine 'mpv.exe'
$exeSha = '9114ed8100da6b89c5053486392e6c69a8ef6917704a2837b2b81b1f4bd03000'
$archiveSha = 'f9becefe40e2a29d2ce5f3ab231ff094f9cf3e4038ff014cfe4a0c09ad90e79e'
$url = 'https://github.com/shinchiro/mpv-winbuild-cmake/releases/download/20261015/mpv-x86_64-20261015-git-492bae0768.7z'
if (Test-Path -LiteralPath $exe) {
    if ((Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne $exeSha) {
        throw 'Existing engine/mpv.exe is different. Back it up before replacing it.'
    }
    Write-Output 'mpv.exe already verified.'
    return
}
$temp = Join-Path $engine ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
$download = Join-Path $temp 'mpv.7z'
$binary = Join-Path $temp 'mpv.exe'
try {
    if (!$Archive) {
        $Archive = $download
        $ProgressPreference = 'SilentlyContinue'
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $download
    }
    if ((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne $archiveSha) {
        throw 'Unexpected mpv archive hash.'
    }
    & tar.exe -xf $Archive -C $temp mpv.exe
    if ($LASTEXITCODE -ne 0) {throw 'Failed to extract mpv.exe.'}
    if ((Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash -ne $exeSha) {
        throw 'Unexpected mpv executable hash.'
    }
    [IO.File]::Move($binary, $exe)
    Write-Output 'Verified and installed engine/mpv.exe.'
} finally {
    foreach ($path in @($download, $binary)) {
        if (Test-Path -LiteralPath $path) {Remove-Item -LiteralPath $path}
    }
    [IO.Directory]::Delete($temp)
}
