[CmdletBinding()]
param(
    [Parameter(Position=0)]
    [ValidateSet('Main','BO','POS','Login')]
    [string]$Module = 'Main',
    [switch]$CheckOnly,
    [switch]$DedicatedWindow
)
$ErrorActionPreference = 'Stop'
if ([Environment]::MachineName -ne 'DESKTOP-BPP5KM1') { throw 'This launcher is restricted to the CBOS testing PC.' }
$bin = (Resolve-Path (Join-Path $PSScriptRoot '..\src\Clovent.Desktop\bin\Debug\net10.0-windows')).Path
$exe = Join-Path $bin 'Clovent.Desktop.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build Debug x64 first.' }
$auto = $Module -ne 'Login'
$target = if ($Module -eq 'POS') { 'POS' } else { 'Main' }
if ($auto) {
    $status = & (Join-Path $PSScriptRoot 'QaAutoLogin.ps1') -Action Status
    if (!$status.MatchesLocalDatabaseAndAccount) { throw 'No matching QA credential. Run Tools\QaAutoLogin.ps1 -Action Status with the enrolled Windows account.' }
    $source = (Get-Content -Raw (Join-Path $PSScriptRoot '..\src\Clovent.Desktop\appsettings.Development.json') | ConvertFrom-Json).QaAutoLogin
    $built = (Get-Content -Raw (Join-Path $bin 'appsettings.Development.json') | ConvertFrom-Json).QaAutoLogin
    foreach ($key in 'Username','AuthenticationMode','CredentialKey') {
        if ($source.$key -cne $built.$key) { throw 'Debug QA configuration is stale. Rebuild Debug x64.' }
    }
}
# Windows can group Debug and Release under the same desktop app identity.
# Give the unmodified Debug apphost a distinct process name for UI automation.
if ($DedicatedWindow -and !$CheckOnly) {
    $qaHost = Join-Path $bin 'Clovent.Desktop.QA.exe'
    if (!(Test-Path -LiteralPath $qaHost) -or (Get-FileHash -LiteralPath $qaHost).Hash -ne (Get-FileHash -LiteralPath $exe).Hash) {
        Copy-Item -LiteralPath $exe -Destination $qaHost -Force
    }
    $exe = $qaHost
}
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $exe
$info.WorkingDirectory = $bin
$info.UseShellExecute = $false
$info.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Development'
$info.EnvironmentVariables['Platform__EnvironmentName'] = 'Development'
$info.EnvironmentVariables['QaAutoLogin__Enabled'] = $auto.ToString()
$info.EnvironmentVariables['QaAutoLogin__StartupForm'] = $target
$info.EnvironmentVariables['CBOS_TERMINAL_ID'] = 'QA-DEC15'
$info.EnvironmentVariables['CBOS_QA_FILE_PRINTER_TERMINAL'] = 'bf2af5b0-ec63-4553-8f0b-3ace72a2d5d5'
$info.EnvironmentVariables['CBOS_QA_SHIFT_FILE_TERMINAL'] = $info.EnvironmentVariables['CBOS_QA_FILE_PRINTER_TERMINAL']
if ($CheckOnly) { return [pscustomobject]@{Module=$Module; StartupForm=$target; AutoLogin=$auto; Ready=$true} }
[System.Diagnostics.Process]::Start($info).Id
