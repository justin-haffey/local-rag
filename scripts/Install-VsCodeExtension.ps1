[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CodeCommand,
    [Parameter(Mandatory)][string]$VsixPath,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$UserDataDirectory,
    [string]$ExtensionsDirectory
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-LocalRagExtensionMigration {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$CodeCommand,
        [Parameter(Mandatory)][string]$VsixPath,
        [Parameter(Mandatory)][string]$Version,
        [string]$UserDataDirectory,
        [string]$ExtensionsDirectory
    )
    if (-not (Test-Path -LiteralPath $CodeCommand -PathType Leaf)) { throw 'VS Code command-line launcher is unavailable.' }
    if (-not (Test-Path -LiteralPath $VsixPath -PathType Leaf)) { throw 'LocalGhost VSIX is unavailable.' }
    if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a three-part LocalGhost extension version.' }
    if ([string]::IsNullOrWhiteSpace($UserDataDirectory) -ne [string]::IsNullOrWhiteSpace($ExtensionsDirectory)) { throw 'Both isolated VS Code directories are required together.' }
    $scope = @()
    if ($UserDataDirectory) { $scope = @('--user-data-dir', $UserDataDirectory, '--extensions-dir', $ExtensionsDirectory) }
    $currentId = 'ghostworx-llc.local-rag'
    $legacyId = 'starlinx-llc.local-rag'
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($VsixPath)
    try {
        $entry = $archive.GetEntry('extension/package.json')
        if ($null -eq $entry) { throw 'LocalGhost VSIX package manifest is missing.' }
        $reader = [IO.StreamReader]::new($entry.Open())
        try { $package = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
        if ("$($package.publisher).$($package.name)" -ne $currentId -or $package.version -ne $Version) { throw 'LocalGhost VSIX identity/version does not match the requested migration.' }
    } finally { $archive.Dispose() }
    function Invoke-Code([string[]]$CommandArguments) {
        # Windows PowerShell represents native stderr as ErrorRecord objects.
        # Keep diagnostics, but judge CLI success by its exit code, not warnings.
        $priorPreference = $ErrorActionPreference
        try {
            $ErrorActionPreference = 'Continue'
            $output = @(& $CodeCommand @scope @CommandArguments 2>&1)
            $codeExit = $LASTEXITCODE
        } finally { $ErrorActionPreference = $priorPreference }
        if ($codeExit -ne 0) { throw "VS Code command failed with exit code $codeExit ($($CommandArguments[0])). Legacy extension is not removed unless the new registration was verified." }
        return $output | ForEach-Object { "$_".Trim() }
    }
    $before = @(Invoke-Code -CommandArguments @('--list-extensions', '--show-versions'))
    $currentWasInstalled = @($before | Where-Object { $_ -match ('^' + [regex]::Escape($currentId) + '@') }).Count -gt 0
    try {
        Invoke-Code -CommandArguments @('--install-extension', $VsixPath, '--force') | Out-Host
        $registered = @(Invoke-Code -CommandArguments @('--list-extensions', '--show-versions'))
        if ($registered -notcontains "$currentId@$Version") { throw "VS Code did not register $currentId@$Version. The legacy extension has been retained." }
        if (@($registered | Where-Object { $_ -match ('^' + [regex]::Escape($legacyId) + '@') }).Count -gt 0) {
            Invoke-Code -CommandArguments @('--uninstall-extension', $legacyId) | Out-Host
            $registered = @(Invoke-Code -CommandArguments @('--list-extensions', '--show-versions'))
            if ($registered -notcontains "$currentId@$Version" -or @($registered | Where-Object { $_ -match ('^' + [regex]::Escape($legacyId) + '@') }).Count -gt 0) {
                throw 'VS Code publisher migration did not finish.'
            }
        }
    } catch {
        $migrationFailure = $_
        # Only roll back a newly introduced identity when the fallback is
        # still registered. Never remove the last verified working identity.
        $remaining = @(Invoke-Code -CommandArguments @('--list-extensions', '--show-versions'))
        $legacyStillInstalled = @($remaining | Where-Object { $_ -match ('^' + [regex]::Escape($legacyId) + '@') }).Count -gt 0
        $newStillInstalled = @($remaining | Where-Object { $_ -match ('^' + [regex]::Escape($currentId) + '@') }).Count -gt 0
        if (-not $currentWasInstalled -and $legacyStillInstalled -and $newStillInstalled) {
            Invoke-Code -CommandArguments @('--uninstall-extension', $currentId) | Out-Host
            $remaining = @(Invoke-Code -CommandArguments @('--list-extensions', '--show-versions'))
            if (@($remaining | Where-Object { $_ -match ('^' + [regex]::Escape($currentId) + '@') }).Count -gt 0) { throw 'Publisher migration and rollback failed. Inspect VS Code registrations before reloading.' }
        }
        throw $migrationFailure
    }
    Write-Host "Verified $currentId@$Version. Reload existing VS Code windows to activate the updated extension."
}

if ($MyInvocation.InvocationName -ne '.') { Invoke-LocalRagExtensionMigration @PSBoundParameters }
