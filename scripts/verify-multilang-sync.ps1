<#
.SYNOPSIS
    AegisGlobal Frontend MultiLang & EN/VI Key Parity Verifier (13-Language Gate)
.DESCRIPTION
    Ensures all namespaces registered in Frontend/src/i18n.ts have canonical EN and VI
    locale files, checks JSON validity and key parity for core namespaces (omniwork, isms),
    and verifies useTranslation usage in modern UI modules.
#>
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "=== AEGIS MULTILANG 13-LANGUAGE GATE ===" -ForegroundColor Cyan

$failures = New-Object System.Collections.Generic.List[string]
$localesDir = "Frontend/public/locales"

function Get-FlatKeys($obj, $prefix = "") {
    $keys = New-Object System.Collections.Generic.List[string]
    foreach ($p in $obj.PSObject.Properties) {
        $k = if ($prefix) { "$prefix.$($p.Name)" } else { $p.Name }
        if ($p.Value -is [PSCustomObject]) {
            foreach ($sub in (Get-FlatKeys $p.Value $k)) { $keys.Add($sub) }
        } else {
            $keys.Add($k)
        }
    }
    return $keys
}

# 1. Check EN & VI presence for OmniWork & ISMS + full 13-language parity
$langs13 = @('vi','en','zh','es','fr','ru','hi','pt','id','lo','ja','ko','ar')
foreach ($ns in @('omniwork', 'isms', 'smartform')) {
    $enPath = "$localesDir/en/$ns.json"
    if (-not (Test-Path $enPath)) {
        $failures.Add("Missing canonical EN locale: $enPath")
        continue
    }
    $enKeys = Get-FlatKeys (Get-Content $enPath -Raw -Encoding UTF8 | ConvertFrom-Json)

    foreach ($l in $langs13) {
        $p = "$localesDir/$l/$ns.json"
        if (-not (Test-Path $p)) {
            $failures.Add("Missing 13-lang locale file: $p")
            continue
        }
        try {
            $lKeys = Get-FlatKeys (Get-Content $p -Raw -Encoding UTF8 | ConvertFrom-Json)
            $missing = $enKeys | Where-Object { $_ -notin $lKeys }
            if ($missing.Count -gt 0) {
                $failures.Add("$p missing $($missing.Count) EN canonical keys: $($missing -join ', ')")
            }
        } catch {
            $failures.Add("Invalid JSON in ${p}: $_")
        }
    }
}
Write-Host "[1/3] Checked 26 locale JSON files across 13 languages for omniwork & isms."

# 2. Verify i18n.ts has fallbackLng configured with en + vi
$i18nContent = Get-Content "Frontend/src/i18n.ts" -Raw -Encoding UTF8
if ($i18nContent -notmatch "fallbackLng" -or $i18nContent -notmatch "'en'" -or $i18nContent -notmatch "'vi'") {
    $failures.Add("Frontend/src/i18n.ts must configure fallbackLng with EN and VI.")
}
Write-Host "[2/3] Verified Frontend/src/i18n.ts EN/VI fallback configuration."

# 3. Verify modern pages use useTranslation
$modernPages = @(
    "Frontend/src/pages/omniwork/OmniWorkDashboardPage.tsx",
    "Frontend/src/pages/omniwork/CskhPortalPage.tsx",
    "Frontend/src/pages/isms/IsmsGovernancePage.tsx",
    "Frontend/src/pages/smartform/SmartFormWorkspacePage.tsx"
)
foreach ($page in $modernPages) {
    if (Test-Path $page) {
        $txt = Get-Content $page -Raw -Encoding UTF8
        if ($txt -notmatch "useTranslation") {
            $failures.Add("Page missing useTranslation(): $page")
        }
    }
}
Write-Host "[3/3] Verified useTranslation() wiring in modern pages."

if ($failures.Count -gt 0) {
    Write-Host "`nMULTILANG GATE FAILURES ($($failures.Count)):" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    exit 1
}

Write-Host "`nALL MULTILANG 13-LANGUAGE CHECKS PASSED." -ForegroundColor Green
exit 0
