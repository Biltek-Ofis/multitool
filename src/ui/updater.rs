use crate::{config, engine::download, engine::logging::Logger, engine::meta, platform};
use fltk::app;
use std::path::PathBuf;
use std::sync::mpsc;
use std::thread;

pub fn start() {
    if cfg!(debug_assertions) {
        return;
    }
    let (tx, rx) = mpsc::channel::<PathBuf>();
    thread::spawn(move || {
        if let Ok(m) = meta::fetch() {
            if m.version.trim() != config::APP_VERSION {
                let dest = platform::update_stage_path();
                let url = format!(
                    "{}?v={}",
                    config::UPDATE_EXE_URL,
                    crate::util::random_u32() % 100000
                );
                if download::download_file(&format!(""), &url, &dest, &Logger::null()).is_ok() {
                    let _ = tx.send(dest);
                }
            }
        }
    });
    app::add_timeout3(1.0, move |handle| {
        if let Ok(path) = rx.try_recv() {
            super::dialogs::message(
                "Güncelleme",
                "Bir güncelleme mevcut! Uygulama güncellenip yeniden başlatılacak.",
            );
            platform::apply_update(&path);
            std::process::exit(0);
        }
        app::repeat_timeout3(1.0, handle);
    });
}
