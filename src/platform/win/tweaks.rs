use super::{
    process::{run_powershell, run_streaming, spawn_detached, Enc},
    registry::{self as reg, Hive},
    scripts,
    sys::os_build,
};
use crate::engine::logging::Logger;
use std::io;

const WIN8: u32 = 9200;
const WIN10: u32 = 10240;
const WIN11: u32 = 22000;

pub enum PrinterFix {
    Done,
    NeedRestart,
}

fn report<T>(log: &Logger, what: &str, r: io::Result<T>) -> bool {
    match r {
        Ok(_) => true,
        Err(e) => {
            log.info(&format!("{what} yazılamadı: {e}"));
            false
        }
    }
}

fn notify_shell() {
    use windows_sys::Win32::UI::Shell::SHChangeNotify;
    unsafe {
        SHChangeNotify(0x0800_0000, 0x1000, std::ptr::null(), std::ptr::null());
    }
}

const HIDE_PATHS: [&str; 2] = [
    r"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel",
    r"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\ClassicStartMenu",
];

pub fn enable_desktop_icons(log: &Logger) {
    log.info("Masaüstü simgeleri etkinleştiriliyor...");
    const GUIDS: [&str; 8] = [
        "{20D04FE0-3AEA-1069-A2D8-08002B30309D}",
        "{645FF040-5081-101B-9F08-00AA002F954E}",
        "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}",
        "{26EE0668-A00A-44D7-9371-BEB064C98683}",
        "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}",
        "{21EC2020-3AEA-1069-A2DD-08002B30309D}",
        "{59031a47-3f72-44a7-89c5-5595fe6b30ee}",
        "{F02C1A65-96B2-4456-9E44-98A7276340DF}",
    ];
    let mut ok = true;
    for p in HIDE_PATHS {
        for g in GUIDS {
            ok &= report(log, g, reg::set_dword(Hive::CurrentUser, p, g, 0));
        }
    }
    ok &= report(
        log,
        "HideIcons",
        reg::set_dword(
            Hive::CurrentUser,
            r"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
            "HideIcons",
            0,
        ),
    );
    if ok {
        log.info("Kayıt defteri güncellendi.");
    }
    notify_shell();
    log.info("Masaüstü yenilendi. Tüm simgeler aktif!");
}

pub fn apply_theme(log: &Logger) {
    log.info("Windows teması düzenleniyor...");
    let desktop = r"Control Panel\Desktop";
    let cdm = r"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    let mut ok = true;
    ok &= report(log, "WallpaperStyle", reg::set_string(Hive::CurrentUser, desktop, "WallpaperStyle", "10"));
    ok &= report(log, "TileWallpaper", reg::set_string(Hive::CurrentUser, desktop, "TileWallpaper", "0"));
    ok &= report(log, "RotatingLockScreenEnabled", reg::set_dword(Hive::CurrentUser, cdm, "RotatingLockScreenEnabled", 0));
    ok &= report(log, "RotatingLockScreenOverlayEnabled", reg::set_dword(Hive::CurrentUser, cdm, "RotatingLockScreenOverlayEnabled", 0));
    for p in HIDE_PATHS {
        ok &= report(log, "HideDesktopIcons", reg::set_dword(Hive::CurrentUser, p, "{2cc5ca98-6485-489a-920e-b3e88a6ccb30}", 1));
        ok &= report(log, "HideDesktopIcons", reg::set_dword(Hive::CurrentUser, p, "{2cc5ca98-6485-489a-920e-b3e88a6ccce3}", 1));
    }
    if ok {
        log.info("Kayıt defteri güncellendi.");
    }
    if os_build() >= WIN10 {
        run_powershell(scripts::CLEAR_SPOTLIGHT_CACHE, log);
    }

    let wallpaper = r"C:\Windows\Web\Wallpaper\Windows\img0.jpg";
    if std::path::Path::new(wallpaper).exists() {
        use windows_sys::Win32::UI::WindowsAndMessaging::SystemParametersInfoW;
        let mut wide: Vec<u16> = wallpaper.encode_utf16().chain(std::iter::once(0)).collect();
        unsafe {
            SystemParametersInfoW(0x0014, 0, wide.as_mut_ptr() as *mut core::ffi::c_void, 0x03);
        }
    }
    notify_shell();
    log.info("Masaüstü teması ayarlandı!");
}

pub fn network_settings(log: &Logger) {
    let quiet = Logger::null();

    log.info("Ağ Bulma açılıyor..");
    let discovery = [
        "@FirewallAPI.dll,-32752",
        "Network Discovery",
        "Ağ Bulma",
    ];
    enable_firewall_groups(&discovery, &quiet, log, "Ağ Bulma");

    log.info("Dosya ve Yazıcı Paylaşımı açılıyor..");
    let sharing = [
        "@FirewallAPI.dll,-28502",
        "File and Printer Sharing",
        "Dosya ve Yazıcı Paylaşımı",
    ];
    enable_firewall_groups(&sharing, &quiet, log, "Dosya ve Yazıcı Paylaşımı");

    log.info("Ortak (Public) klasör paylaşımı açılıyor..");
    let public = std::env::var("PUBLIC").unwrap_or_else(|_| r"C:\Users\Public".into());
    let (_, name_out) = run_powershell(scripts::EVERYONE_NAME, &quiet);
    let everyone = name_out.lines().next().map(|s| s.trim()).filter(|s| !s.is_empty()).unwrap_or("Everyone").to_string();
    run_streaming("net.exe", "share Public /delete /y", Enc::Oem, &quiet);
    let (ok, _) = run_streaming(
        "net.exe",
        &format!("share Public=\"{public}\" /GRANT:\"{everyone},FULL\""),
        Enc::Oem,
        log,
    );
    if ok {
        log.info("[OK] Public paylaşımı oluşturuldu.");
    } else {
        log.info("[HATA] Public paylaşımı oluşturulamadı.");
    }
    let (ok, _) = run_streaming(
        "icacls.exe",
        &format!("\"{public}\" /grant *S-1-1-0:(OI)(CI)F"),
        Enc::Oem,
        &quiet,
    );
    if ok {
        log.info("[OK] Public klasörü NTFS izinlerine Everyone/FullControl eklendi.");
    }

    log.info("Parola korumalı paylaşım kapatılıyor..");
    let lsa = r"SYSTEM\CurrentControlSet\Control\Lsa";
    let lanman = r"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters";
    let policy = r"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
    let mut ok = true;
    ok &= report(log, "everyoneincludesanonymous", reg::set_dword(Hive::LocalMachine, lsa, "everyoneincludesanonymous", 1));
    ok &= report(log, "restrictnullsessaccess", reg::set_dword(Hive::LocalMachine, lanman, "restrictnullsessaccess", 0));
    ok &= report(log, "LimitBlankPasswordUse", reg::set_dword(Hive::LocalMachine, lsa, "LimitBlankPasswordUse", 0));
    ok &= report(log, "LocalAccountTokenFilterPolicy", reg::set_dword(Hive::LocalMachine, policy, "LocalAccountTokenFilterPolicy", 1));
    if ok {
        log.info("[OK] Parola korumalı paylaşım registry ayarları uygulandı.");
    }
    run_powershell(scripts::GUEST_ACCOUNT, log);

    log.info("Tüm ayarlar uygulandı.");
    log.info("[UYARI] Parola korumalı paylaşım ayarının arayüze yansıması için YENİDEN BAŞLATMA gerekebilir.");
}

fn enable_firewall_groups(groups: &[&str], quiet: &Logger, log: &Logger, title: &str) {
    let mut any = false;
    for g in groups {
        let (ok, _) = run_streaming(
            "netsh.exe",
            &format!("advfirewall firewall set rule group=\"{g}\" new enable=Yes"),
            Enc::Oem,
            quiet,
        );
        any |= ok;
    }
    if any {
        log.info(&format!("{title} açıldı.."));
    } else {
        log.info(&format!("{title} için güvenlik duvarı kuralı bulunamadı/açılamadı."));
    }
}
pub fn win_office_activate(log: &Logger) {
    log.info("Windows/Office etkinleştirme arayüzü açılıyor.");
    let (ok, _) = run_powershell(scripts::WIN_OFFICE_ACTIVATE, log);
    log.info(if ok { "Windows/Office etkinleştirme arayüzü başarıyla açıldı." } else { "Windows/Office etkinleştirme arayüzü açılamadı." });
}
pub fn fix_guest_access(log: &Logger) {
    log.info("Ağ konuk erişimi düzeltme başlatılıyor...");
    let lanman = r"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters";
    let mut ok = true;
    for (k, v) in [
        ("AllowInsecureGuestAuth", 1u32),
        ("RequireSecureNegotiate", 0),
        ("RequireSecuritySignature", 0),
        ("EnableSecuritySignature", 0),
    ] {
        ok &= report(log, k, reg::set_dword(Hive::LocalMachine, lanman, k, v));
        if k == "AllowInsecureGuestAuth" {
            ok &= report(
                log,
                k,
                reg::set_dword(
                    Hive::LocalMachine,
                    r"SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation",
                    k,
                    v,
                ),
            );
        }
    }
    if os_build() >= WIN8 {
        let (success, _) = run_powershell(scripts::SMB_CLIENT, log);
        ok &= success;
    }
    if !ok {
        log.info("Ağ konuk erişimi düzeltilemedi.");
        return;
    }
    log.raw("");
    log.raw("Ağ konuk erişimi düzeltildi. Son adım olarak şunları yapın:");
    log.raw("    Açılan \"Yerel Grup İlkesi Düzenleyicisi\" penceresinde");
    log.raw("    Soldan:");
    log.raw("    Bilgisayar Yapılandırması > Yönetim şablonları > Ağ > Lanman İş İstasyonu");
    log.raw("    Sağ tarafa geçip:");
    log.raw("    \"Güvenli olmayan konuk oturum açma işlemlerini etkinleştir\"");
    log.raw("    Seçeneğine çift tıklayıp etkin olarak ayarlayın.");
    log.raw("    Daha sonra alttan \"Uygula\" sonra \"Tamam\"a tıklayın");
    spawn_detached("cmd.exe", "/c start \"\" gpedit.msc");
    log.info("Ağ konuk erişimi düzeltildi. Restart gerekli.");
}

pub fn fix_printer(log: &Logger) -> PrinterFix {
    log.info("Yazıcı paylaşımı düzeltme başlatılıyor...");
    log.info("Gerekli kayıt defteri girdileri ekleniyor.");
    let mut ok = true;
    ok &= report(log, "RpcAuthnLevelPrivacyEnabled", reg::set_dword(Hive::LocalMachine, r"SYSTEM\CurrentControlSet\Control\Print", "RpcAuthnLevelPrivacyEnabled", 0));
    ok &= report(log, "RpcUseNamedPipeProtocol", reg::set_dword(Hive::LocalMachine, r"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC", "RpcUseNamedPipeProtocol", 1));
    ok &= report(log, "RpcProtocols", reg::set_dword(Hive::LocalMachine, r"SOFTWARE\Policies\Microsoft\Windows NT\Printers", "RpcProtocols", 1));
    if ok {
        log.info("Gerekli kayıt defteri girdileri eklendi.");
    }

    log.info("Yazdırma Biriktiricisi hizmeti yeniden başlatılıyor.");
    run_streaming("net.exe", "stop spooler /y", Enc::Oem, log);
    let (started, _) = run_streaming("net.exe", "start spooler", Enc::Oem, log);
    if !started {
        return PrinterFix::NeedRestart;
    }
    log.info("Yazıcı paylaşımı düzeltme tamamlandı.");
    spawn_detached("cmd.exe", "/c start \"\" gpedit.msc");
    log.raw("");
    log.raw("Son olarak açılan \"Yerel Grup İlkesi Düzenleyicisi\" penceresinde");
    log.raw("(açılmazsa Çalıştır'a gpedit.msc yazın):");
    log.raw("    Bilgisayar Yapılandırması > Yönetim Şablonları > Yazıcılar bölümünde");
    log.raw("    \"RPC bağlantı ayarlarını yapılandır\" seçeneğine çift tıklayın.");
    log.raw("    Açılan pencerede özelliği etkinleştirin.");
    log.raw("    Daha sonra sol altındaki \"Giden RPC bağlantıları için kullanılacak protokol\" seçeneğini");
    log.raw("    \"Adlandırılmış kanallar üzerinden RPC\" olarak değiştirin.");
    log.raw("    Daha sonra alttan \"Uygula\" sonra \"Tamam\"a tıklayın");
    log.raw("    Artık yazıcıya bağlanmayı deneyebilirsiniz.");
    PrinterFix::Done
}

pub fn install_missing_features(log: &Logger) {
    log.info("Eksik özellikler yükleniyor...");
    if os_build() < WIN8 {
        log.info("Bu özellik Windows 8 ve üzerinde desteklenir (AppX paketleri).");
        return;
    }
    let (ok, _) = run_powershell(scripts::MISSING_FEATURES, log);
    log.info(if ok { "Eksik özellikler yüklendi." } else { "Eksik özellikler yüklenemedi." });
}

pub fn set_sql_disk(log: &Logger) -> bool {
    log.info("SQL disk bölümlemesi düzenleme başlatılıyor...");
    if os_build() < WIN10 {
        log.info("Bu ayar yalnızca Windows 10/11 (stornvme sürücüsü) için geçerlidir.");
        return false;
    }
    let r = reg::set_multi_string(
        Hive::LocalMachine,
        r"SYSTEM\CurrentControlSet\Services\stornvme\Parameters\Device",
        "ForcedPhysicalSectorSizeInBytes",
        &["* 4095"],
    );
    match r {
        Ok(()) => {
            log.info("SQL disk bölümlemesi düzenlendi.");
            true
        }
        Err(e) => {
            log.info(&format!("SQL disk bölümlemesi düzenleme başarısız: {e}"));
            false
        }
    }
}

pub fn disk_sector_info(log: &Logger) -> Option<String> {
    if os_build() < WIN8 {
        log.info("Bu kontrol Windows 8 ve üzerinde desteklenir (fsutil sectorinfo).");
        return None;
    }
    let sink = std::sync::Arc::new(std::sync::Mutex::new(String::new()));
    let s2 = sink.clone();
    let collector = Logger::new(move |line| s2.lock().unwrap().push_str(&line));
    let (ok, _) = run_streaming("fsutil.exe", "fsinfo sectorinfo C:", Enc::Oem, &collector);
    if ok {
        let out = sink.lock().unwrap().clone();
        Some(out)
    } else {
        None
    }
}

pub fn classic_context_menu(enable_old: bool, log: &Logger) {
    let name = if enable_old { "Eski" } else { "Yeni" };
    log.info(&format!("{name} sağ tık menüsü etkinleştiriliyor..."));
    if os_build() < WIN11 {
        log.info("Bu özellik yalnızca Windows 11'de geçerlidir.");
        return;
    }
    let guids = [
        r"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32",
        r"Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32",
    ];
    let mut ok = true;
    for p in guids {
        let r = if enable_old {
            reg::set_string(Hive::CurrentUser, p, "", "")
        } else {
            reg::delete_value(Hive::CurrentUser, p, "")
        };
        ok &= report(log, p, r);
    }
    if !ok {
        log.info(&format!("{name} sağ tık menüsü etkinleştirme başarısız."));
        return;
    }
    restart_explorer(log);
    log.info(&format!("{name} sağ tık menüsü etkinleştirildi."));
}

fn restart_explorer(log: &Logger) {
    let quiet = Logger::null();
    run_streaming("taskkill.exe", "/f /im explorer.exe", Enc::Oem, &quiet);
    std::thread::sleep(std::time::Duration::from_millis(1500));
    let (_, out) = run_streaming("tasklist.exe", "/fi \"imagename eq explorer.exe\"", Enc::Oem, &quiet);
    if !out.to_lowercase().contains("explorer.exe") {
        let windir = std::env::var("windir").unwrap_or_else(|_| r"C:\Windows".into());
        spawn_detached(&format!("{windir}\\explorer.exe"), "");
        log.info("Explorer yeniden başlatıldı.");
    }
}
