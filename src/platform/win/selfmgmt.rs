use std::os::windows::process::CommandExt;
use std::path::{Path, PathBuf};
use std::process::Command;

const CREATE_NO_WINDOW: u32 = 0x0800_0000;

fn exe_path() -> PathBuf {
    std::env::current_exe().unwrap_or_else(|_| PathBuf::from("BiltekMultiTool.exe"))
}

pub fn app_name() -> String {
    exe_path()
        .file_stem()
        .map(|s| s.to_string_lossy().into_owned())
        .unwrap_or_else(|| "BiltekMultiTool".into())
}

pub fn update_stage_path() -> PathBuf {
    let exe = exe_path();
    let dir = exe.parent().map(|p| p.to_path_buf()).unwrap_or_default();
    dir.join(format!("{}.update", app_name()))
}

pub fn restart_computer() {
    let _ = Command::new("shutdown")
        .args(["/r", "/t", "5"])
        .creation_flags(CREATE_NO_WINDOW)
        .spawn();
}

const WAIT_LOOP: &str = r#"@echo off
chcp 65001 >nul
timeout /t 2 /nobreak >nul
:waitloop
tasklist /fi "imagename eq {exe_name}" | find /i "{exe_name}" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto waitloop
)
"#;

fn run_bat(name: &str, body: &str, exe: &Path, new_file: Option<&Path>) {
    let exe_name = exe
        .file_name()
        .map(|s| s.to_string_lossy().into_owned())
        .unwrap_or_default();
    let content = format!("{WAIT_LOOP}{body}")
        .replace("{exe_name}", &exe_name)
        .replace("{target}", &exe.to_string_lossy())
        .replace(
            "{new}",
            &new_file.map(|p| p.to_string_lossy().into_owned()).unwrap_or_default(),
        );
    let bat = std::env::temp_dir().join(format!("{name}-{}.bat", crate::util::random_u32()));
    if std::fs::write(&bat, content).is_err() {
        return;
    }
    let _ = Command::new("cmd.exe")
        .raw_arg(format!("/c \"\"{}\"\"", bat.to_string_lossy()))
        .creation_flags(CREATE_NO_WINDOW)
        .spawn();
}

pub fn apply_update(new_file: &Path) {
    let body = "move /y \"{new}\" \"{target}\" >nul\nstart \"\" \"{target}\"\ndel /A:H /f /q \"%~f0\"\ndel /f /q \"%~f0\"\n";
    run_bat("biltek-update", body, &exe_path(), Some(new_file));
}

pub fn destroy() {
    let body = "del /f /q \"{target}\"\ndel /A:H /f /q \"%~f0\"\ndel /f /q \"%~f0\"\n";
    run_bat("biltek-destroy", body, &exe_path(), None);
}
