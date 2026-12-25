# Signed Android App Bundle for Google Play. The first run also creates the upload key.
# Key and password live in the signing folder, which git ignores. Back that folder up; never share or commit it.
param([int]$Build = 1, [string]$Folder = "$PSScriptRoot\signing", [string]$Alias = 'qaryafarm')
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.5.0f1-x86_64\Editor'
$java = "$editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin"
$key = "$Folder\qaryafarm-upload.keystore"; $passFile = "$Folder\password.txt"
if (Get-Process Unity -ErrorAction SilentlyContinue) { Write-Host 'Unity is running. Close it first.' -ForegroundColor Red; exit 1 }
try {
    if (-not (Test-Path $key)) {
        if (Test-Path $passFile) { Write-Host 'A password file exists without its key. Restore the key from your backup.' -ForegroundColor Red; exit 1 }
        New-Item -ItemType Directory -Force $Folder | Out-Null
        & icacls.exe $Folder /inheritance:r /grant:r "${env:USERNAME}:(OI)(CI)F" 'SYSTEM:(OI)(CI)F' | Out-Null
        $bytes = New-Object byte[] 24; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); $rng.GetBytes($bytes); $rng.Dispose()
        [IO.File]::WriteAllText($passFile, [BitConverter]::ToString($bytes).Replace('-', '').ToLower())
        $env:QARYA_KEYSTORE_PASS = [IO.File]::ReadAllText($passFile)
        & "$java\keytool.exe" -genkeypair -keystore $key -alias $Alias -keyalg RSA -keysize 2048 -validity 10950 -dname 'CN=Qarya Farm' -storepass:env QARYA_KEYSTORE_PASS -keypass:env QARYA_KEYSTORE_PASS
        if ($LASTEXITCODE -ne 0) { Write-Host 'The key was not created.' -ForegroundColor Red; exit 1 }
        Write-Host 'Created the upload key.'
    }
    $env:QARYA_KEYSTORE_PASS = [IO.File]::ReadAllText($passFile).Trim()
    & "$java\keytool.exe" -list -keystore $key -alias $Alias -storepass:env QARYA_KEYSTORE_PASS | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host 'Wrong password.' -ForegroundColor Red; exit 1 }
    $env:QARYA_KEYSTORE = $key; $env:QARYA_KEY_ALIAS = $Alias; $env:QARYA_BUILD = "$Build"; $env:QARYA_APK = ''
    Write-Host 'Building. This takes several minutes, leave the window open.'
    $p = Start-Process "$editor\Unity.exe" -ArgumentList "-batchmode -quit -buildTarget Android -projectPath `"$PSScriptRoot`" -executeMethod Qarya.EditorTools.PhoneBuild.Android -logFile `"$PSScriptRoot\Logs\aab.log`"" -PassThru -Wait
    if ($p.ExitCode -ne 0 -or -not (Select-String -Quiet 'QARYA android Succeeded' "$PSScriptRoot\Logs\aab.log")) { Write-Host 'The build failed. Go back to Claude, it can read the log.' -ForegroundColor Red; exit 1 }
    & "$java\jarsigner.exe" -verify "$PSScriptRoot\Build\Android\QaryaFarm.aab" | Select-Object -First 3
    Write-Host "Done. Go back to Claude. Keep a backup of $Folder" -ForegroundColor Green
}
finally { 'QARYA_KEYSTORE', 'QARYA_KEYSTORE_PASS', 'QARYA_KEY_ALIAS', 'QARYA_BUILD', 'QARYA_APK' | ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue } }
