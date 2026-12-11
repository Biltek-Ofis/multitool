use std::io;
use winreg::enums::*;
use winreg::RegKey;

#[derive(Clone, Copy)]
pub enum Hive {
    LocalMachine,
    CurrentUser,
}

fn root(h: Hive) -> RegKey {
    RegKey::predef(match h {
        Hive::LocalMachine => HKEY_LOCAL_MACHINE,
        Hive::CurrentUser => HKEY_CURRENT_USER,
    })
}

const WRITE64: u32 = KEY_WRITE | KEY_WOW64_64KEY;
const READ64: u32 = KEY_READ | KEY_WOW64_64KEY;

pub fn set_dword(h: Hive, path: &str, name: &str, value: u32) -> io::Result<()> {
    let (key, _) = root(h).create_subkey_with_flags(path, WRITE64)?;
    key.set_value(name, &value)
}

pub fn set_string(h: Hive, path: &str, name: &str, value: &str) -> io::Result<()> {
    let (key, _) = root(h).create_subkey_with_flags(path, WRITE64)?;
    let v = value.to_string();
    key.set_value(name, &v)
}

pub fn set_multi_string(h: Hive, path: &str, name: &str, values: &[&str]) -> io::Result<()> {
    let (key, _) = root(h).create_subkey_with_flags(path, WRITE64)?;
    let v: Vec<String> = values.iter().map(|s| s.to_string()).collect();
    key.set_value(name, &v)
}

pub fn delete_value(h: Hive, path: &str, name: &str) -> io::Result<()> {
    let key = root(h).open_subkey_with_flags(path, WRITE64)?;
    match key.delete_value(name) {
        Err(e) if e.kind() == io::ErrorKind::NotFound => Ok(()),
        other => other,
    }
}

pub fn read_string(h: Hive, path: &str, name: &str) -> Option<String> {
    let key = root(h).open_subkey_with_flags(path, READ64).ok()?;
    key.get_value::<String, _>(name).ok()
}
