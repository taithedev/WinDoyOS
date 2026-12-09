param(
    [Parameter(Mandatory=$false)][string]$Directory = (Get-Location).Path
)
$ErrorActionPreference = 'Stop'
$iso = Join-Path $Directory 'FlowOS-amd64.iso'
$manifest = Join-Path $Directory 'SHA256SUMS'
if (!(Test-Path -LiteralPath $iso -PathType Leaf)) { throw "Missing FlowOS-amd64.iso. Extract the GitHub artifact ZIP first." }
if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) { throw "Missing SHA256SUMS. Extract it from the same ZIP." }
$entries = @(Get-Content -LiteralPath $manifest | Where-Object { $_ -match '^[0-9a-fA-F]{64}\s+\*?FlowOS-amd64\.iso\s*$' })
if ($entries.Count -ne 1) { throw "Expected exactly one SHA256 entry for FlowOS-amd64.iso." }
$expected = ($entries[0] -split '\s+')[0]
$actual = (Get-FileHash -LiteralPath $iso -Algorithm SHA256).Hash
if ($actual -ne $expected) { throw "SHA256 mismatch. Do not boot this ISO; download it again." }
Write-Host "SHA256 verified: $actual"
Write-Host "ISO ready: $iso"
