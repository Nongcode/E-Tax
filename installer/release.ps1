# Phát hành bản cập nhật lên GitHub Releases để app trên máy khách bấm "Kiểm tra cập nhật" là cài được.
# Trước khi chạy: tăng <Version> trong E-Tax\E-Tax.csproj (vd 1.0.0 -> 1.0.1), đã `gh auth login`.
# Chạy: powershell -NoProfile -ExecutionPolicy Bypass -File installer\release.ps1 -Notes "Sửa lỗi ..."
param([Parameter(Mandatory = $true)][string]$Notes)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$root = Split-Path -Parent $PSScriptRoot
$cmd = Get-Command gh -ErrorAction SilentlyContinue
$gh = if ($cmd) { $cmd.Source } else { "$env:ProgramFiles\GitHub CLI\gh.exe" }
if (-not (Test-Path -LiteralPath $gh)) { Write-Host 'Chua cai GitHub CLI (gh). Cai: winget install GitHub.cli' -ForegroundColor Yellow; exit 1 }

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'publish-v1.ps1')
if ($LASTEXITCODE -ne 0) { exit 1 }

$version = [regex]::Match((Get-Content -LiteralPath (Join-Path $root 'E-Tax\E-Tax.csproj') -Raw), '<Version>\s*([^<\s]+)\s*</Version>').Groups[1].Value
$setup = Join-Path $root 'artifacts\E-Tax-Setup.exe'
$sha = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash.ToLowerInvariant()
$tag = "v$version"

# PowerShell 5.1: chuyển hướng stderr của lệnh ngoài dưới 'Stop' sẽ thành lỗi, nên tạm hạ xuống
$ErrorActionPreference = 'Continue'
& $gh release view $tag --repo hoanglanse04/E-Tax-releases *> $null
$exists = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = 'Stop'
if ($exists) { Write-Host "Da co ban $tag tren GitHub. Hay tang <Version> trong E-Tax.csproj." -ForegroundColor Yellow; exit 1 }

# App đối chiếu SHA-256 của file tải về với dòng này (dự phòng khi GitHub không trả "digest")
$body = "$Notes`n`nSHA-256: $sha"
& $gh release create $tag $setup --repo hoanglanse04/E-Tax-releases --title "E-Tax $version" --notes $body --latest
if ($LASTEXITCODE -ne 0) { Write-Host 'Tao release that bai.' -ForegroundColor Yellow; exit 1 }
Write-Host "Da phat hanh $tag. May khach bam 'Kiem tra cap nhat' trong app de cai."
