[CmdletBinding()]
param([Parameter(Mandatory)][string]$TestRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repository = Split-Path -Parent $PSScriptRoot
$boundary = [IO.Path]::GetFullPath((Join-Path $repository 'artifacts/runs')).TrimEnd('\') + '\'
$DataDirectory = [IO.Path]::GetFullPath($TestRoot)
if (-not $DataDirectory.StartsWith($boundary, [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $DataDirectory)) { throw 'Use a new task-owned test root inside artifacts/runs.' }
New-Item -ItemType Directory -Path $DataDirectory | Out-Null
$launcher = Join-Path $repository 'src/LocalRag.Host/Start-LocalRag.ps1'
$tokens = $null; $parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($launcher, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'Launcher parse failure.' }
$function = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Read-OrCreateSecret' }, $true)
if ($null -eq $function) { throw 'Shipping credential function was not found.' }
Invoke-Expression $function.Extent.Text
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
$results = @()
foreach ($case in @('new','existing-inherited','existing-protected')) {
    $path = Join-Path $DataDirectory $case
    $priorHash = $null
    if ($case -ne 'new') {
        [IO.File]::WriteAllText($path, 'task-owned-existing-placeholder-credential-0123456789')
        $priorHash = (Get-FileHash -LiteralPath $path).Hash
        if ($case -eq 'existing-protected') {
            $initialAcl = New-Object Security.AccessControl.FileSecurity
            $initialAcl.SetOwner($sid)
            $initialAcl.SetAccessRuleProtection($true,$false)
            $initialAcl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid,'FullControl','Allow')))
            if ($PSVersionTable.PSEdition -eq 'Desktop') { [IO.File]::SetAccessControl($path,$initialAcl) }
            else { [IO.FileSystemAclExtensions]::SetAccessControl([IO.FileInfo]::new($path),$initialAcl) }
        }
    }
    $value = Read-OrCreateSecret $case ''
    if ($value.Length -lt 32) { throw 'Credential validation failed.' }
    $sections = [Security.AccessControl.AccessControlSections]::Access -bor [Security.AccessControl.AccessControlSections]::Owner
    $file = Get-Item -LiteralPath $path
    $actualAcl = if ($PSVersionTable.PSEdition -eq 'Desktop') { $file.GetAccessControl($sections) } else { [IO.FileSystemAclExtensions]::GetAccessControl($file,$sections) }
    $rules = @($actualAcl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier]))
    if (-not $actualAcl.AreAccessRulesProtected -or $actualAcl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne $sid.Value -or $rules.Count -ne 1 -or $rules[0].IdentityReference.Value -ne $sid.Value -or $rules[0].AccessControlType -ne 'Allow' -or $rules[0].FileSystemRights -ne 'FullControl') { throw 'Credential ACL is not protected current-user-only FullControl.' }
    $currentHash = (Get-FileHash -LiteralPath $path).Hash
    if ($priorHash -and $priorHash -ne $currentHash) { throw 'Existing credential bytes changed.' }
    $results += [ordered]@{scenario=$case;passed=$true;originalBytesPreserved=($null -eq $priorHash -or $priorHash -eq $currentHash);protectedCurrentUserOnly=$true;credentialValuePrinted=$false}
}
[ordered]@{launcherSha256=(Get-FileHash -LiteralPath $launcher).Hash;powerShellVersion=$PSVersionTable.PSVersion.ToString();edition=$PSVersionTable.PSEdition;cases=$results;boundary='Invokes exact shipping credential function extracted from trusted local source against new task-owned files only. Does not reproduce every existing-profile SACL condition or launch a host.'} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $DataDirectory 'result.json') -Encoding utf8
Write-Host "PASS $($results.Count) exact shipping credential cases; bytes retained and protected current-user-only ACL verified."
