param(
    [switch]$LiveInstall
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$buildDir = Join-Path $root 'build'
$setupExe = Join-Path $root 'dist\EdgeRedirectorSetup.exe'

if (-not (Test-Path $setupExe)) {
    & (Join-Path $root 'build.ps1')
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw '.NET Framework 4.x csc.exe not found.'
}

$testOut = Join-Path $buildDir 'EdgeRedirector.Tests.exe'
$testSources = @(
    (Join-Path $root 'src\Shared\Strings.cs'),
    (Join-Path $root 'src\Shared\UrlExtractor.cs'),
    (Join-Path $root 'src\Shared\ConfigStore.cs'),
    (Join-Path $root 'src\Shared\BrowserResolver.cs'),
    (Join-Path $root 'src\Shared\RegistryManager.cs'),
    (Join-Path $root 'src\EdgeRedirectorSetup\SetupEngine.cs'),
    (Join-Path $root 'src\EdgeRedirector\Program.cs'),
    (Join-Path $root 'tests\EdgeRedirector.Tests.cs')
)

Write-Host 'Compiling unit test suite...'
& $csc '/nologo' '/target:exe' '/platform:anycpu' '/main:EdgeRedirector.Tests.Program' '/warn:4' '/utf8output' '/codepage:65001' '/reference:System.dll' '/reference:System.Core.dll' "/out:$testOut" $testSources
if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed (exit $LASTEXITCODE)"
}

Write-Host 'Running unit test suite...'
& $testOut
if ($LASTEXITCODE -ne 0) {
    throw "Unit tests failed (exit $LASTEXITCODE)"
}

Write-Host ''
Write-Host '=== CLI Smoke Tests ==='

# Unknown flag -> exit 2
$pUnknown = Start-Process -FilePath $setupExe -ArgumentList '/bogus-flag' -PassThru -Wait -WindowStyle Hidden
if ($pUnknown.ExitCode -ne 2) { throw "Expected exit 2 for /bogus-flag, got $($pUnknown.ExitCode)" }
Write-Host '  [PASS] Unknown flag returns exit 2'

# Unelevated /ifeo-apply check -> exit 5 (or 6 if conflict and elevated)
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    $pIfeo = Start-Process -FilePath $setupExe -ArgumentList '/ifeo-apply' -PassThru -Wait -WindowStyle Hidden
    if ($pIfeo.ExitCode -ne 5) { throw "Expected exit 5 for unelevated /ifeo-apply, got $($pIfeo.ExitCode)" }
    Write-Host '  [PASS] Unelevated /ifeo-apply returns exit 5'
}

# Conflicting CLI flags -> exit 2
$pConflict = Start-Process -FilePath $setupExe -ArgumentList '/status /uninstall' -PassThru -Wait -WindowStyle Hidden
if ($pConflict.ExitCode -ne 2) { throw "Expected exit 2 for conflicting flags, got $($pConflict.ExitCode)" }
Write-Host '  [PASS] Conflicting CLI flags return exit 2'

# Invalid /browser chars or non-exe -> exit 2
$pBadBr = Start-Process -FilePath $setupExe -ArgumentList '/browser "C:\foo.txt"' -PassThru -Wait -WindowStyle Hidden
if ($pBadBr.ExitCode -ne 2) { throw "Expected exit 2 for non-exe /browser, got $($pBadBr.ExitCode)" }
Write-Host '  [PASS] Non-exe /browser returns exit 2'

# Invalid /lang value -> exit 2
$pBadLang = Start-Process -FilePath $setupExe -ArgumentList '/lang fr' -PassThru -Wait -WindowStyle Hidden
if ($pBadLang.ExitCode -ne 2) { throw "Expected exit 2 for invalid /lang fr, got $($pBadLang.ExitCode)" }
Write-Host '  [PASS] Invalid /lang returns exit 2'

# /replace without /ifeo-apply -> exit 2
$pReplaceOnly = Start-Process -FilePath $setupExe -ArgumentList '/replace' -PassThru -Wait -WindowStyle Hidden
if ($pReplaceOnly.ExitCode -ne 2) { throw "Expected exit 2 for /replace without /ifeo-apply, got $($pReplaceOnly.ExitCode)" }
Write-Host '  [PASS] /replace without /ifeo-apply returns exit 2'

# Read-only /status pipe capture test
$statusOut = & $setupExe /status | Out-String
$statusCode = $LASTEXITCODE
Write-Host "  [INFO] /status exit=$statusCode"
if ($statusOut -notmatch 'installed=') {
    throw "Expected key=value output from /status piped capture, got: $statusOut"
}
if ($statusOut -notmatch 'scenario=' -or $statusOut -notmatch 'active_method=' -or $statusOut -notmatch 'protocol_redirect_active=') {
    throw "Expected scenario=/active_method=/protocol_redirect_active= in /status output, got: $statusOut"
}
Write-Host '  [PASS] /status pipe capture includes scenario, active_method, and protocol_redirect_active'

if ($LiveInstall) {
    Write-Host ''
    Write-Host '=== Live Install / Verify / Uninstall Round-Trip ==='
    $installDir = Join-Path $env:LOCALAPPDATA 'EdgeRedirector'
    if (Test-Path (Join-Path $installDir 'EdgeRedirector.exe')) {
        throw "Refusing to run -LiveInstall over an existing user installation at $installDir"
    }
    $hkcuKeysBefore = @{
        Edge = Test-Path 'HKCU:\Software\Classes\microsoft-edge'
        Holo = Test-Path 'HKCU:\Software\Classes\microsoft-edge-holographic'
        ProgId = Test-Path 'HKCU:\Software\Classes\EdgeRedirector.URL'
        State = Test-Path 'HKCU:\Software\EdgeRedirector'
        Uninstall = Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EdgeRedirector'
    }

    # Snapshot pre-existing HKLM IFEO subkeys & values (e.g. MSEdgeRedirect MSER1..4)
    $ifeoKey = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\msedge.exe'
    $ifeoSnapshotBefore = ''
    if (Test-Path $ifeoKey) {
        $rootProps = Get-ItemProperty $ifeoKey -ErrorAction SilentlyContinue
        $subSnap = Get-ChildItem $ifeoKey -ErrorAction SilentlyContinue | Sort-Object PSChildName | ForEach-Object {
            $p = Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue
            "$($_.PSChildName)|$($p.FilterFullPath)|$($p.Debugger)"
        }
        $ifeoSnapshotBefore = "UseFilter=$($rootProps.UseFilter)||" + ($subSnap -join ';;')
    }

    # 1. Silent install
    $pInst = Start-Process -FilePath $setupExe -ArgumentList '/S' -PassThru -Wait -WindowStyle Hidden
    if ($pInst.ExitCode -ne 0) { throw "Silent install failed (exit $($pInst.ExitCode))" }
    foreach ($f in @('EdgeRedirector.exe','EdgeRedirectorSetup.exe','config.ini')) {
        $fp = Join-Path $installDir $f
        if (-not (Test-Path $fp)) { throw "Missing installed file: $fp" }
    }
    Write-Host '  [PASS] Silent install created files in %LOCALAPPDATA%\EdgeRedirector'

    # 2. Verify HKCU keys
    foreach ($k in @(
        'HKCU:\Software\Classes\microsoft-edge',
        'HKCU:\Software\Classes\microsoft-edge-holographic',
        'HKCU:\Software\Classes\EdgeRedirector.URL',
        'HKCU:\Software\EdgeRedirector\Capabilities',
        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EdgeRedirector'
    )) {
        if (-not (Test-Path $k)) { throw "Missing HKCU key after install: $k" }
    }
    Write-Host '  [PASS] All HKCU protocol/app/uninstall keys registered'

    # 3. Verify /status returns 0 and points to us
    $stAfter = & $setupExe /status | Out-String
    $stAfterCode = $LASTEXITCODE
    if ($stAfterCode -ne 0) { throw "Expected /status exit 0 after install, got $stAfterCode`n$stAfter" }
    Write-Host '  [PASS] /status after install returns exit 0'
    $stAfter -split "`r?`n" | Where-Object { $_ -match '^(installed|protocol_handler|protocol_points_to_us|resolved_browser|ifeo_state|userchoice_)' } | ForEach-Object {
        Write-Host "         $_"
    }

    # 4. Verify /browser override preserved across /S reinstall
    $chrome = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
    if (Test-Path $chrome) {
        $pBr = Start-Process -FilePath $setupExe -ArgumentList "/browser `"$chrome`"" -PassThru -Wait -WindowStyle Hidden
        if ($pBr.ExitCode -ne 0) { throw "/browser override failed (exit $($pBr.ExitCode))" }
        $pRe = Start-Process -FilePath $setupExe -ArgumentList '/S' -PassThru -Wait -WindowStyle Hidden
        if ($pRe.ExitCode -ne 0) { throw "Silent reinstall failed (exit $($pRe.ExitCode))" }
        $cfgText = Get-Content (Join-Path $installDir 'config.ini') -Raw
        if ($cfgText -notmatch 'mode=custom') { throw "Reinstall did not preserve config.ini! Contents:`n$cfgText" }
        Write-Host '  [PASS] /S reinstall preserves existing config.ini'
    }

    # 5. Silent uninstall FROM INSIDE %LOCALAPPDATA%\EdgeRedirector\EdgeRedirectorSetup.exe
    $installedSetup = Join-Path $installDir 'EdgeRedirectorSetup.exe'
    $pUn = Start-Process -FilePath $installedSetup -ArgumentList '/uninstall /S' -PassThru -Wait -WindowStyle Hidden
    if ($pUn.ExitCode -ne 0) { throw "Silent uninstall failed (exit $($pUn.ExitCode))" }

    # Wait up to 8s for self-delete cleanup helper
    $deleted = $false
    for ($i = 0; $i -lt 16; $i++) {
        if (-not (Test-Path $installDir)) { $deleted = $true; break }
        Start-Sleep -Milliseconds 500
    }
    if (-not $deleted) { throw "Install dir still exists after uninstall: $installDir" }
    Write-Host '  [PASS] Self-run /uninstall /S deleted %LOCALAPPDATA%\EdgeRedirector completely'

    # 6. Verify zero leftover HKCU keys
    foreach ($k in @(
        'HKCU:\Software\Classes\microsoft-edge',
        'HKCU:\Software\Classes\microsoft-edge-holographic',
        'HKCU:\Software\Classes\EdgeRedirector.URL',
        'HKCU:\Software\EdgeRedirector',
        'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EdgeRedirector'
    )) {
        if (Test-Path $k) { throw "Leftover HKCU key after uninstall: $k" }
    }
    $regAppVal = (Get-ItemProperty 'HKCU:\Software\RegisteredApplications' -ErrorAction SilentlyContinue).EdgeRedirector
    if ($regAppVal) { throw "Leftover RegisteredApplications value: $regAppVal" }
    Write-Host '  [PASS] Zero leftover HKCU keys or values after uninstall'

    # 7. Verify unrelated IFEO keys and values untouched
    $ifeoSnapshotAfter = ''
    if (Test-Path $ifeoKey) {
        $rootPropsA = Get-ItemProperty $ifeoKey -ErrorAction SilentlyContinue
        $subSnapA = Get-ChildItem $ifeoKey -ErrorAction SilentlyContinue | Sort-Object PSChildName | ForEach-Object {
            $p = Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue
            "$($_.PSChildName)|$($p.FilterFullPath)|$($p.Debugger)"
        }
        $ifeoSnapshotAfter = "UseFilter=$($rootPropsA.UseFilter)||" + ($subSnapA -join ';;')
    }
    if ($ifeoSnapshotBefore -ne $ifeoSnapshotAfter) {
        throw "Unrelated HKLM IFEO keys/values changed!`nBefore: $ifeoSnapshotBefore`nAfter : $ifeoSnapshotAfter"
    }
    Write-Host '  [PASS] Pre-existing third-party IFEO keys and values completely untouched'
}

Write-Host ''
Write-Host 'ALL TESTS PASSED.'
