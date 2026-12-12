pub const WIN_OFFICE_ACTIVATE: &str = r##"
irm https://get.activated.win/ | iex
"##;

pub const GUEST_ACCOUNT: &str = r##"
function Log($m, $l) { Write-Host "[$l] $m" }
try {
    $acc = Get-WmiObject Win32_UserAccount -Filter "LocalAccount=True AND SID LIKE 'S-1-5-21-%-501'"
    if (-not $acc) { Log "Guest hesabı bulunamadı." "UYARI"; exit 0 }
    $name = $acc.Name
    $guest = [ADSI]"WinNT://./$name,user"
    $DISABLED = 0x0002
    $NOEXPIRE = 0x10000
    $flags = [int]$guest.UserFlags.Value
    if ($flags -band $DISABLED) {
        $guest.UserFlags = $flags -bxor $DISABLED
        $guest.SetInfo()
        Log "Guest hesabı etkinleştirildi ($name)." "OK"
        $flags = [int]$guest.UserFlags.Value
    }
    if (-not ($flags -band $NOEXPIRE)) {
        $guest.UserFlags = $flags -bor $NOEXPIRE
        $guest.SetInfo()
        Log "Guest hesabı şifresi 'hiçbir zaman dolmaz' olarak ayarlandı." "OK"
    }
    try {
        $guest.SetPassword("")
        $guest.SetInfo()
        Log "Guest hesabının şifresi kaldırıldı." "OK"
    } catch {
        Log "Guest şifresi kaldırılamadı (yerel parola politikası engelliyor olabilir): $($_.Exception.Message)" "UYARI"
    }
} catch {
    Log "Guest hesabı ayarlanırken hata: $($_.Exception.Message)" "HATA"
}
"##;

pub const EVERYONE_NAME: &str = r##"
(New-Object System.Security.Principal.SecurityIdentifier("S-1-1-0")).Translate([System.Security.Principal.NTAccount]).Value
"##;

pub const MISSING_FEATURES: &str = r##"
Get-AppXPackage -AllUsers | Where-Object { $_.InstallLocation -like '*SystemApps*' } | ForEach-Object { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $_.InstallLocation 'AppXManifest.xml') }
"##;

pub const SMB_CLIENT: &str =
    "Set-SmbClientConfiguration -RequireSecuritySignature $false -EnableSecuritySignature $false -Force";

pub const CLEAR_SPOTLIGHT_CACHE: &str = r##"
Remove-Item -Path "$env:LOCALAPPDATA\Packages\Microsoft.Windows.ContentDeliveryManager_cw5n1h2txyewy\Settings\*" -Force -ErrorAction SilentlyContinue
"##;
