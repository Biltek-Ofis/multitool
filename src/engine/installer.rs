use crate::engine::{
    download,
    logging::Logger,
    meta::{Category, DownloadItem, Meta},
};
use crate::platform::{self, Enc};
use std::path::Path;

pub fn install_category(meta: &Meta, cat: Category, log: &Logger) {
    for item in meta.items(cat) {
        if item.download {
            install_item(item, log);
        }
    }
    log.info("Kurulumlar tamamlandı.");
}

fn url_stem(url: &str) -> String {
    let no_query = url.split(['?', '#']).next().unwrap_or(url);
    let seg = no_query.rsplit('/').next().unwrap_or(no_query);
    Path::new(seg)
        .file_stem()
        .map(|s| s.to_string_lossy().into_owned())
        .unwrap_or_else(|| seg.to_string())
}

fn strip_arch(name: &str) -> String {
    let mut s = name;
    if let Some(x) = s.strip_suffix("_x64") {
        s = x;
    }
    if let Some(x) = s.strip_suffix("_x32") {
        s = x;
    }
    s.to_string()
}

pub fn install_item(item: &DownloadItem, log: &Logger) {
    let id = crate::util::random_u32() % 1000;
    let bit = if platform::is_64bit_os() { "64" } else { "32" };
    let url = item.url().replace("%b", bit);
    let name = url_stem(&url);
    let name_raw = strip_arch(&name);

    let dir = std::env::temp_dir().join(format!("{}-{}", platform::app_name(), id));
    let _ = std::fs::create_dir_all(&dir);

    let download_path = match item.kind() {
        "run" => dir.join(format!("{name}.exe")),
        "desktop" => {
            let d = platform::desktop_dir();
            let _ = std::fs::create_dir_all(&d);
            d.join(format!("{name}.exe"))
        }
        _ => return,
    };

    log.info(&format!("{name_raw} indirmesi başlıyor..."));
    if let Err(e) = download::download_file(&format!("{name_raw}"), &url, &download_path, log) {
        log.info(&format!("Hata: {e}"));
        return;
    }
    log.info("İndirme Tamamlandı!");

    if item.kind() == "desktop" {
        log.info(&format!("{name_raw} masaüstüne indirildi."));
        return;
    }

    log.info(&format!("{name_raw} kurulumu çalıştırılıyor..."));
    let exe = download_path.to_string_lossy().into_owned();
    if item.run_after_install {
        let (ok, _) = platform::run_streaming(&exe, item.arguments(), Enc::Oem, log);
        if ok {
            log.info(&format!("{name_raw} programı çalıştırılıyor."));
            platform::spawn_detached(item.installed_location(), "");
        }
    } else {
        platform::spawn_detached(&exe, item.arguments());
    }
}
