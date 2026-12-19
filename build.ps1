$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$buildDir = Join-Path $root 'build'
$distDir = Join-Path $root 'dist'

New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

# Locate inbox .NET Framework 4.x csc.exe (64-bit preferred)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw '.NET Framework 4.x csc.exe not found.'
}

Write-Host "Using compiler: $csc"

$sharedSources = @(
    (Join-Path $root 'src\Shared\AssemblyVersion.cs'),
    (Join-Path $root 'src\Shared\Strings.cs'),
    (Join-Path $root 'src\Shared\UrlExtractor.cs'),
    (Join-Path $root 'src\Shared\ConfigStore.cs'),
    (Join-Path $root 'src\Shared\BrowserResolver.cs'),
    (Join-Path $root 'src\Shared\RegistryManager.cs')
)

# 1. Build lightweight redirector binary (EdgeRedirector.exe) with its own manifest & icon
$iconPath = Join-Path $root 'assets\EdgeRedirector.ico'
if (-not (Test-Path $iconPath)) {
    throw "Icon file not found: $iconPath"
}
$redirectorOut = Join-Path $buildDir 'EdgeRedirector.exe'
$redirectorManifest = Join-Path $root 'src\EdgeRedirector\app.manifest'
$redirectorSources = $sharedSources + @((Join-Path $root 'src\EdgeRedirector\Program.cs'))
$args1 = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/warn:4',
    '/utf8output',
    '/codepage:65001',
    '/reference:System.dll',
    '/reference:System.Core.dll',
    "/win32icon:$iconPath",
    "/win32manifest:$redirectorManifest",
    "/out:$redirectorOut"
) + $redirectorSources

Write-Host 'Building EdgeRedirector.exe...'
& $csc $args1
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $redirectorOut)) {
    throw "EdgeRedirector.exe build failed (exit $LASTEXITCODE)"
}

# 2. Build single-EXE GUI setup wizard (EdgeRedirectorSetup.exe) with embedded EdgeRedirector.exe
$setupOut = Join-Path $distDir 'EdgeRedirectorSetup.exe'
$manifestPath = Join-Path $root 'src\EdgeRedirectorSetup\app.manifest'
$setupSources = $sharedSources + @(
    (Join-Path $root 'src\EdgeRedirectorSetup\SetupEngine.cs'),
    (Join-Path $root 'src\EdgeRedirectorSetup\Program.cs'),
    (Join-Path $root 'src\EdgeRedirectorSetup\WizardForm.cs')
)

$args2 = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/warn:4',
    '/utf8output',
    '/codepage:65001',
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    "/win32icon:$iconPath",
    "/win32manifest:$manifestPath",
    "/resource:$redirectorOut,EdgeRedirector.exe",
    "/out:$setupOut"
) + $setupSources

Write-Host 'Building dist\EdgeRedirectorSetup.exe...'
& $csc $args2
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $setupOut)) {
    throw "EdgeRedirectorSetup.exe build failed (exit $LASTEXITCODE)"
}

Write-Host ''
Write-Host '=== Build Outputs ==='
foreach ($f in @($redirectorOut, $setupOut)) {
    $item = Get-Item $f
    $hash = (Get-FileHash -Path $f -Algorithm SHA256).Hash
    Write-Host ("{0}  |  {1:N0} bytes  |  SHA256: {2}" -f $item.FullName, $item.Length, $hash)
}
