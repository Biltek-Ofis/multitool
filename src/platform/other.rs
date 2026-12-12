use crate::engine::logging::Logger;
use std::path::{Path, PathBuf};

pub fn os_build() -> u32 {
    0
}
pub fn is_64bit_os() -> bool {
    cfg!(target_pointer_width = "64")
}
pub fn desktop_dir() -> PathBuf {
    std::env::var_os("HOME")
        .map(|h| PathBuf::from(h).join("Desktop"))
        .unwrap_or_else(|| PathBuf::from("."))
}
pub fn local_time_hms() -> String {
    let secs = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_secs())
        .unwrap_or(0);
    format!("{:02}:{:02}:{:02}", (secs / 3600) % 24, (secs / 60) % 60, secs % 60)
}
pub fn app_name() -> String {
    std::env::current_exe()
        .ok()
        .and_then(|p| p.file_stem().map(|s| s.to_string_lossy().into_owned()))
        .unwrap_or_else(|| "multitool".into())
}

#[derive(Clone, Copy)]
pub enum Enc {
    Utf8,
    #[allow(dead_code)]
    Oem,
}

pub fn run_streaming(program: &str, args: &str, _enc: Enc, log: &Logger) -> (bool, String) {
    let out = std::process::Command::new(program)
        .args(args.split_whitespace())
        .output();
    match out {
        Ok(o) => {
            let text = String::from_utf8_lossy(&o.stdout).into_owned();
            for l in text.lines() {
                log.raw(l);
            }
            (o.status.success(), text)
        }
        Err(e) => (false, e.to_string()),
    }
}
pub fn spawn_detached(program: &str, args: &str) {
    let _ = std::process::Command::new(program)
        .args(args.split_whitespace())
        .spawn();
}
pub fn restart_computer() {}
pub fn update_stage_path() -> PathBuf {
    std::env::temp_dir().join("multitool.update")
}
pub fn apply_update(_new_file: &Path) {}
pub fn destroy() {}

pub mod keyboard {
    pub fn install() {}
    pub fn uninstall() {}
    pub fn is_down(_code: usize) -> bool {
        false
    }
}

pub mod tweaks {
    use super::*;
    pub enum PrinterFix {
        Done,
        NeedRestart,
    }
    fn unsupported(log: &Logger) {
        log.info("Bu özellik bu işletim sisteminde henüz desteklenmiyor.");
    }
    pub fn enable_desktop_icons(l: &Logger) {
        unsupported(l)
    }
    pub fn apply_theme(l: &Logger) {
        unsupported(l)
    }
    pub fn network_settings(l: &Logger) {
        unsupported(l)
    }
    pub fn fix_guest_access(l: &Logger) {
        unsupported(l)
    }
    pub fn fix_printer(l: &Logger) -> PrinterFix {
        unsupported(l);
        PrinterFix::Done
    }
    pub fn win_office_activate(log: &Logger) {
        unsupported(l)
    }
    pub fn install_missing_features(l: &Logger) {
        unsupported(l)
    }
    pub fn set_sql_disk(l: &Logger) -> bool {
        unsupported(l);
        false
    }
    pub fn disk_sector_info(l: &Logger) -> Option<String> {
        unsupported(l);
        None
    }
    pub fn classic_context_menu(_enable_old: bool, l: &Logger) {
        unsupported(l)
    }
}
