# Windows PowerShell 5.1. Run under the same Windows account as Visual Studio.
[CmdletBinding()]
param(
    [ValidateSet('Status','Save','Enable','Disable','Switch','Remove')]
    [string]$Action = 'Status',
    [ValidateSet('Password','PIN')][string]$Mode,
    [ValidateSet('POS','Main')][string]$StartupForm,
    [switch]$ApproveLocalTestDatabase
)
$ErrorActionPreference = 'Stop'
if ([Environment]::MachineName -ne 'DESKTOP-BPP5KM1') { throw 'QaAutoLogin.ps1 is restricted to the CBOS testing PC (DESKTOP-BPP5KM1).' }
$desktop = Join-Path $PSScriptRoot '..\src\Clovent.Desktop'
$source = Join-Path $desktop 'appsettings.Development.json'
$settings = (Get-Content -LiteralPath $source -Raw | ConvertFrom-Json).QaAutoLogin
$key = $settings.CredentialKey
if ($key -notmatch '\ACBOS-QA-[a-zA-Z0-9._-]{1,96}\z') { throw 'Invalid QA credential target.' }
if (-not ('CbosQaVault' -as [type])) {
    Add-Type -TypeDefinition @"
using System;
using System.Security;
using System.ComponentModel;
using System.Runtime.InteropServices;
public static class CbosQaVault {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    private struct Entry {
        public UInt32 Flags, Type;
        public string Target, Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME Written;
        public UInt32 Size;
        public IntPtr Blob;
        public UInt32 Persistence, Count;
        public IntPtr Attributes, Alias;
        public string User;
    }
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern bool CredWriteW(ref Entry entry, int flags);
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern bool CredReadW(string key, int type, int flags, out IntPtr ptr);
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern bool CredDeleteW(string key, int type, int flags);
    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr ptr);
    public static bool Exists(string key, string user, string tag) {
        IntPtr ptr;
        if (!CredReadW(key,1,0,out ptr)) {
            int code = Marshal.GetLastWin32Error();
            if (code == 1168) return false;
            throw new Win32Exception(code);
        }
        try {
            Entry e = (Entry)Marshal.PtrToStructure(ptr,typeof(Entry));
            if (e.Blob != IntPtr.Zero) { for(int i=0;i<e.Size;i++) Marshal.WriteByte(e.Blob,i,0); }
            if(e.Comment == null || !e.Comment.StartsWith("CBOS-QA-v1|",StringComparison.Ordinal))
                throw new InvalidOperationException("Target belongs to another application. Choose another QA key.");
            return String.IsNullOrEmpty(tag) || (e.Size>0 && e.Persistence==2 &&
                String.Equals(tag,e.Comment,StringComparison.OrdinalIgnoreCase) &&
                String.Equals(user,e.User,StringComparison.OrdinalIgnoreCase));
        } finally { CredFree(ptr); }
    }
    public static void Save(string key,string user,string tag,SecureString value) {
        if(value.Length<1 || value.Length>1280) throw new ArgumentException("Invalid credential length.");
        Entry e = new Entry();
        e.Type=1; e.Target=key; e.User=user; e.Comment=tag; e.Persistence=2;
        e.Size=(uint)value.Length*2;
        e.Blob=Marshal.SecureStringToCoTaskMemUnicode(value);
        try {
            if(!CredWriteW(ref e,0)) throw new Win32Exception(Marshal.GetLastWin32Error());
        } finally { Marshal.ZeroFreeCoTaskMemUnicode(e.Blob); }
    }
    public static void Remove(string key) {
        if(Exists(key,null,null) && !CredDeleteW(key,1,0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}
"@
}

function Get-CbosApprovalTag {
    $db = New-Object System.Data.SqlClient.SqlConnection 'Server=lpc:.;Database=Clovent_BusinessOperatingSystem;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5'
    try {
        $db.Open()
        $cmd = $db.CreateCommand()
        $cmd.CommandText = "SELECT database_guid FROM sys.database_recovery_status WHERE database_id=DB_ID() AND SERVERPROPERTY('InstanceName') IS NULL AND CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))=@pc"
        [void]$cmd.Parameters.AddWithValue('@pc',[Environment]::MachineName)
        $id = $cmd.ExecuteScalar()
        if ($id -isnot [guid] -or $id -eq [guid]::Empty) { throw 'Cannot verify local database identity.' }
        return "CBOS-QA-v1|$([Environment]::MachineName)|$id|$($settings.AuthenticationMode)"
    } finally { $db.Dispose() }
}

function Save-CbosQaOptions {
    # Only the non-secret QA section is changed. Other settings, including developer edits, remain intact.
    $json = $settings | ConvertTo-Json -Depth 2
    $pattern = [regex]'(?i)"QaAutoLogin"\s*:\s*\{[^{}]*\}'
    foreach ($file in @($source, (Join-Path $desktop 'bin\Debug\net10.0-windows\appsettings.Development.json'))) {
        if (!(Test-Path -LiteralPath $file)) { continue }
        $text = [IO.File]::ReadAllText($file)
        if ($pattern.Matches($text).Count -ne 1) { throw 'Missing QA settings. Rebuild Debug and retry.' }
        $updated = $pattern.Replace($text, [Text.RegularExpressions.MatchEvaluator]{param($m) '"QaAutoLogin": ' + $json})
        $null = $updated | ConvertFrom-Json
        [IO.File]::WriteAllText($file,$updated,(New-Object Text.UTF8Encoding($false)))
    }
}

switch ($Action) {
    'Save' {
        if (!$ApproveLocalTestDatabase) { throw 'Save requires -ApproveLocalTestDatabase for this PC and its local Clovent_BusinessOperatingSystem QA database.' }
        if (!$Mode) { throw 'Specify -Mode Password or -Mode PIN.' }
        $settings.AuthenticationMode = $Mode
        $tag = Get-CbosApprovalTag
        $null = [CbosQaVault]::Exists($key,$null,$null)
        $settings.Username = (Read-Host 'CBOS QA username').Trim()
        if (!$settings.Username) { throw 'A username is required.' }
        $value = Read-Host "Enter QA $Mode privately" -AsSecureString
        try { [CbosQaVault]::Save($key,$settings.Username,$tag,$value) }
        finally { $value.Dispose() }
        $settings.Enabled = $false
        if ($StartupForm) { $settings.StartupForm = $StartupForm }
    }
    'Enable' {
        if (![CbosQaVault]::Exists($key,$settings.Username,(Get-CbosApprovalTag))) { throw 'Save a matching QA credential for this database first.' }
        if ($StartupForm) { $settings.StartupForm = $StartupForm }
        $settings.Enabled = $true
    }
    'Disable' { $settings.Enabled = $false }
    'Switch' {
        if (!$StartupForm) { throw 'Specify -StartupForm POS or -StartupForm Main.' }
        $settings.StartupForm = $StartupForm
    }
    'Remove' {
        [CbosQaVault]::Remove($key)
        $settings.Username = ''
        $settings.Enabled = $false
    }
}
if ($Action -ne 'Status') { Save-CbosQaOptions }
$present = [CbosQaVault]::Exists($key,$null,$null)
[pscustomobject]@{
    CredentialPresent = $present
    MatchesLocalDatabaseAndAccount = ($present -and [CbosQaVault]::Exists($key,$settings.Username,(Get-CbosApprovalTag)))
    Enabled = $settings.Enabled
    AuthenticationMode = $settings.AuthenticationMode
    StartupForm = $settings.StartupForm
}
