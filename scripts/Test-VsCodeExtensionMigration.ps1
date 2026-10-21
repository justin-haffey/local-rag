[CmdletBinding()]
param([Parameter(Mandatory)][string]$TestRoot, [switch]$NativeCliStub)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repository = Split-Path -Parent $PSScriptRoot
$boundary = [IO.Path]::GetFullPath((Join-Path $repository 'artifacts/runs')).TrimEnd('\') + '\'
$root = [IO.Path]::GetFullPath($TestRoot)
if (-not $root.StartsWith($boundary, [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $root)) { throw 'Use a new test root within repository artifacts/runs.' }
New-Item -ItemType Directory -Path $root | Out-Null
$stub = Join-Path $root 'code-stub.ps1'
$statePath = Join-Path $root 'state.json'
$vsix = Join-Path $root 'migration.vsix'
@'
$state = Get-Content -LiteralPath $env:LOCALRAG_MIGRATION_TEST_STATE -Raw | ConvertFrom-Json
$state.calls += ,@($args)
$global:LASTEXITCODE = 0
if ($args -contains '--install-extension') {
    if ($state.mode -eq 'install-fails') { $global:LASTEXITCODE = 7 }
    elseif ($state.mode -ne 'missing-new-registration') { $state.registered = @($state.registered | Where-Object { $_ -notlike 'ghostworx-llc.local-rag@*' }) + 'ghostworx-llc.local-rag@0.2.0'; if ($state.mode -eq 'partial-install-fails') { $global:LASTEXITCODE = 9 } }
} elseif ($args -contains '--uninstall-extension') {
    $id = $args[[Array]::IndexOf($args, '--uninstall-extension') + 1]
    if ($id -eq 'starlinx-llc.local-rag' -and $state.mode -in @('uninstall-fails', 'existing-dual-fails')) { $global:LASTEXITCODE = 8 }
    elseif ($id -ne 'starlinx-llc.local-rag' -or $state.mode -ne 'legacy-remains') { $state.registered = @($state.registered | Where-Object { $_ -notlike "$id@*" }) }
} elseif ($args -contains '--list-extensions') { $state.registered }
else { throw 'Unexpected CLI operation.' }
$state | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $env:LOCALRAG_MIGRATION_TEST_STATE -Encoding utf8
if ($env:LOCALRAG_MIGRATION_NATIVE_CHILD -eq '1') { exit $global:LASTEXITCODE }
'@ | Set-Content -LiteralPath $stub -Encoding utf8
if ($NativeCliStub) {
    $commandStub = Join-Path $root 'code-stub.cmd'
    @'
@echo off
echo Benign native CLI warning on stderr 1>&2
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "%~dp0code-stub.ps1" %*
exit /b %errorlevel%
'@ | Set-Content -LiteralPath $commandStub -Encoding ascii
    $stub = $commandStub
}
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::Open($vsix, [IO.Compression.ZipArchiveMode]::Create)
try {
    $writer = [IO.StreamWriter]::new($zip.CreateEntry('extension/package.json').Open())
    try { $writer.Write('{"publisher":"ghostworx-llc","name":"local-rag","version":"0.2.0"}') } finally { $writer.Dispose() }
} finally { $zip.Dispose() }
. (Join-Path $PSScriptRoot 'Install-VsCodeExtension.ps1') -CodeCommand $stub -VsixPath $vsix -Version '0.2.0'
$results = @()
$priorState = $env:LOCALRAG_MIGRATION_TEST_STATE
$priorChild = $env:LOCALRAG_MIGRATION_NATIVE_CHILD
try {
    $env:LOCALRAG_MIGRATION_TEST_STATE = $statePath
    if ($NativeCliStub) { $env:LOCALRAG_MIGRATION_NATIVE_CHILD = '1' }
    foreach ($mode in @('upgrade', 'fresh', 'repair', 'install-fails', 'partial-install-fails', 'missing-new-registration', 'uninstall-fails', 'legacy-remains', 'existing-dual-fails')) {
        $initial = if ($mode -eq 'fresh') { @() } elseif ($mode -eq 'repair') { @('ghostworx-llc.local-rag@0.2.0') } elseif ($mode -eq 'existing-dual-fails') { @('ghostworx-llc.local-rag@0.2.0', 'starlinx-llc.local-rag@0.1.0') } else { @('starlinx-llc.local-rag@0.1.0') }
        @{ mode = $mode; registered = @($initial); calls = @() } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $statePath -Encoding utf8
        $failed = $false
        try { Invoke-LocalRagExtensionMigration -CodeCommand $stub -VsixPath $vsix -Version '0.2.0' -UserDataDirectory (Join-Path $root 'user data') -ExtensionsDirectory (Join-Path $root 'extensions') }
        catch { $failed = $true }
        $state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
        $expectedFailure = $mode -in @('install-fails', 'partial-install-fails', 'missing-new-registration', 'uninstall-fails', 'legacy-remains', 'existing-dual-fails')
        if ($failed -ne $expectedFailure) { throw "Unexpected result: $mode" }
        $uninstalls = @($state.calls | Where-Object { $_ -contains '--uninstall-extension' })
        if ($mode -in @('install-fails', 'missing-new-registration') -and ($uninstalls.Count -ne 0 -or $state.registered -notcontains 'starlinx-llc.local-rag@0.1.0')) { throw 'Failed install removed legacy extension.' }
        if ($mode -eq 'upgrade') {
            if ($state.calls.Count -ne 5 -or $state.calls[0] -notcontains '--list-extensions' -or $state.calls[1] -notcontains '--install-extension' -or $state.calls[2] -notcontains '--list-extensions' -or $state.calls[3] -notcontains '--uninstall-extension' -or $state.calls[4] -notcontains '--list-extensions') { throw 'Migration ordering changed.' }
            if ($state.registered -contains 'starlinx-llc.local-rag@0.1.0' -or $state.registered -notcontains 'ghostworx-llc.local-rag@0.2.0') { throw 'Migration did not leave exactly the new identity.' }
        }
        if ($mode -in @('partial-install-fails', 'uninstall-fails', 'legacy-remains') -and ($state.registered -notcontains 'starlinx-llc.local-rag@0.1.0' -or $state.registered -contains 'ghostworx-llc.local-rag@0.2.0')) { throw 'Failed migration did not roll back the newly introduced identity.' }
        if ($mode -eq 'existing-dual-fails' -and ($state.registered -notcontains 'starlinx-llc.local-rag@0.1.0' -or $state.registered -notcontains 'ghostworx-llc.local-rag@0.2.0')) { throw 'Failed repair removed a pre-existing identity.' }
        foreach ($call in $state.calls) { if ($call -notcontains '--user-data-dir' -or $call -notcontains '--extensions-dir') { throw 'CLI operation escaped isolated scope.' } }
        $results += @{ scenario = $mode; expectedFailure = $expectedFailure; passed = $true; calls = $state.calls }
    }
    $rejected = $false
    try { Invoke-LocalRagExtensionMigration -CodeCommand $stub -VsixPath $vsix -Version '0.3.0' } catch { $rejected = $true }
    if (-not $rejected) { throw 'Wrong-version VSIX was accepted.' }
    $results += @{ scenario = 'wrong-vsix-version'; passed = $true }
} finally {
    $env:LOCALRAG_MIGRATION_TEST_STATE = $priorState
    $env:LOCALRAG_MIGRATION_NATIVE_CHILD = $priorChild
    $results | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $root 'results.json') -Encoding utf8
}
Write-Host "PASS $($results.Count) migration scenarios."
