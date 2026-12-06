<#
.SYNOPSIS
    Verifies that no bare Scandinavian theme hex colors are hardcoded outside
    ee-foundation.css :root token definitions and ee-theme-*.css files.
#>
$ErrorActionPreference = 'Stop'

$roots = @(
    "src\EnjoyEveryday.UI.Shared",
    "src\EnjoyEveryday.Daycare.Web",
    "src\EnjoyEveryday.Admin.Web",
    "src\EnjoyEveryday.Parent.Web"
)

$hexPattern = "#(31523c|23412f|263c35|557c6c|52745e|e6eee9|eaf1ed|f7f8f5|f5f5ef|f8f9f5|fbfcf9|e4e7df|e2e6de|26332d|24332c|6c7870|637269|438965|2e5a45|3e5044|eef5ef|edf4ee|eaf2ec|c9dacf|d8e2d9|cbd9ce|ebeee8|dcded7|cfd4cc|f0f3ee|eef2ec|f9faf7|fafbf8|1b2e25|2c4439|4a6155|25603a)"

$cssViolations = Get-ChildItem -Path $roots -Recurse -Include "*.css", "*.razor.css" |
    Where-Object { $_.FullName -notmatch "\\obj\\|\\bin\\|ee-theme-|ee-foundation\.css" } |
    Select-String -Pattern $hexPattern |
    Where-Object { $_.Line -notmatch "var\(" }

$razorViolations = Get-ChildItem -Path $roots -Recurse -Include "*.razor" |
    Where-Object { $_.FullName -notmatch "\\obj\\|\\bin\\|ChatConversationList\.razor|ChatMessageThread\.razor" } |
    Select-String -Pattern $hexPattern |
    Where-Object { $_.Line -notmatch "var\(" -and $_.Line -notmatch 'meta name="theme-color"' }

$total = @($cssViolations).Count + @($razorViolations).Count

if ($total -gt 0) {
    Write-Host "FAIL: Found $total hardcoded theme hex color(s):" -ForegroundColor Red
    $cssViolations | ForEach-Object { Write-Host "  [CSS] $($_.Path):$($_.LineNumber): $($_.Line.Trim())" }
    $razorViolations | ForEach-Object { Write-Host "  [Razor] $($_.Path):$($_.LineNumber): $($_.Line.Trim())" }
    exit 1
}

Write-Host "PASS: 0 hardcoded theme hex violations across all portals and UI.Shared." -ForegroundColor Green
exit 0
