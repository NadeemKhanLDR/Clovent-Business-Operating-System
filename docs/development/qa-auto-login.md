# CBOS unattended QA startup

Direct application startup defaults to manual sign-in. The QA launcher defaults to Back Office. Use the existing root solution, Clovent.Desktop, Debug x64 and the **Clovent Desktop (Development)** Visual Studio launch profile. Use a dedicated Windows test account and a least-privileged CBOS QA account. Anyone who can run programs as that Windows user can potentially use that account's saved credential. Lock the PC when unattended and remove the entry when testing ends.

## One-time setup

Run Windows PowerShell as the same Windows user who runs the desktop app. Only approve the default local SQL Server database Clovent_BusinessOperatingSystem if it is the isolated test database. The tool reads its database GUID over shared memory with integrated security. Do not use this on a production machine or production copy containing sensitive data.

~~~powershell
Set-Location D:\CBOS\Repository
.\tools\QaAutoLogin.ps1 -Action Status
.\tools\QaAutoLogin.ps1 -Action Save -Mode Password -ApproveLocalTestDatabase
.\tools\QaAutoLogin.ps1 -Action Enable -StartupForm Main
~~~

Enter the CBOS username at the prompt and the password at the masked prompt. For a PIN, replace Password with PIN. Repeat Save to update credentials or renew approval after replacing the database. Save always disables automatic startup until Enable succeeds. Never put secrets in commands, configuration or chat. The script updates only the QA section in the development settings and the corresponding built Debug copy if present. Keep local username and enablement changes out of commits.

## Unattended launch on DESKTOP-BPP5KM1

Use the enrolled Windows user and the local Debug x64 output. The launcher sets Development for its child process and checks credential metadata before automatic startup. No password belongs in arguments or settings.

~~~powershell
.\Tools\Start-CbosQA.ps1 -CheckOnly
.\Tools\Start-CbosQA.ps1
.\Tools\Start-CbosQA.ps1 Login
.\Tools\Start-CbosQA.ps1 POS
~~~

The first command checks readiness. The second signs in to Back Office. The third leaves the normal sign-in form open. In Username, press Enter after typing MAIN or BO for Back Office, or POS for direct operational entry. Case is ignored. The fourth command starts operational POS. Add the optional `-DedicatedWindow` switch when Windows groups Debug and Release under one UI automation identity. This uses a copy of the Debug apphost beside the same application DLL.

Opening Restaurant POS from the signed-in Back Office ribbon with approved local QA settings starts a session labelled **QA drafts only**. It skips attendance and drawer entry. Orders and price history persist in the test database. Use only dedicated drafts, cancel them with a QA reason after testing, and close the POS window to return to Back Office. Payment, refund, kitchen, cash and shift operations are unavailable in this mode. Direct POS from sign-in or the launcher uses the operational gate.

## Start and switch

Restart the process after changing settings. For a direct Debug launch from the repo root, use a dedicated PowerShell session with the Development environment set only in that process.

~~~powershell
$env:DOTNET_ENVIRONMENT = 'Development'
& .\src\Clovent.Desktop\bin\Debug\net10.0-windows\Clovent.Desktop.exe
~~~

~~~powershell
.\tools\QaAutoLogin.ps1 -Action Switch -StartupForm POS
.\tools\QaAutoLogin.ps1 -Action Switch -StartupForm Main
.\tools\QaAutoLogin.ps1 -Action Disable
.\tools\QaAutoLogin.ps1 -Action Remove
~~~

Switch changes only the destination. Disable keeps the credential and disables automatic startup in the saved settings. Explicit shortcuts and the launcher can still use the enrolled credential on the approved PC. Remove deletes it and clears the configured username. Status checks presence and matching metadata without authenticating. Credentials never authorize a privileged operation separately. Normal licensing, workstation, account and permission checks apply. Direct POS requires active attendance and a matching existing open shift for the employee, terminal, branch and warehouse. An occupied register blocks entry before punch-in and offers Back Office only with permission. On an available register, the employee must explicitly confirm any required punch-in or shift opening. QA startup never opens or closes a shift automatically.

## Expected behavior

- The active module title includes **QA AUTO LOGIN ACTIVE**. Explicit logout returns to manual sign-in. Each fresh process gets at most one automatic attempt. An incorrect secret counts as a normal failed authentication, so disable before retrying to avoid lockout.
- If startup fails, use manual sign-in. Check Status, the Development profile, local SQL metadata access, license, permissions and shift ownership. The database check requires the default local instance, shared memory and a matching database GUID. Remote and unverified databases fail closed.
- Release excludes the QA startup path, indicator, options class and credential reader at compile time. The settings alone cannot activate them.

## Checked-in development defaults

~~~json
{
  "QaAutoLogin": {
    "Enabled": false,
    "Username": "",
    "AuthenticationMode": "Password",
    "CredentialKey": "CBOS-QA-AutoLogin",
    "StartupForm": "POS"
  }
}
~~~

## Live acceptance

Start Main and check the title and normal dashboard. Log out and confirm the app stays at Sign in. Exit, switch to POS and restart with an eligible existing shift. Check the POS title, employee and shift. Log out again. Verify that cancelling a required punch-in or opening cash prompt returns to manual sign-in without submitting that operation. Record only non-sensitive evidence. Do not alter protected shifts to force a test.
