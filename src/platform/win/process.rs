use crate::engine::logging::Logger;
use base64::{engine::general_purpose::STANDARD, Engine as _};
use std::io::{BufRead, BufReader, Read};
use std::os::windows::process::CommandExt;
use std::process::{Command, Stdio};
use std::sync::{Arc, Mutex};
use std::thread;

const CREATE_NO_WINDOW: u32 = 0x0800_0000;

#[derive(Clone, Copy)]
pub enum Enc {
    Utf8,
    Oem,
}

fn pump<R: Read + Send + 'static>(
    reader: R,
    enc: Enc,
    is_err: bool,
    log: Logger,
    collected: Arc<Mutex<String>>,
) -> thread::JoinHandle<()> {
    thread::spawn(move || {
        let mut br = BufReader::new(reader);
        let mut buf = Vec::new();
        loop {
            buf.clear();
            match br.read_until(b'\n', &mut buf) {
                Ok(0) | Err(_) => break,
                Ok(_) => {
                    let text = match enc {
                        Enc::Utf8 => String::from_utf8_lossy(&buf).into_owned(),
                        Enc::Oem => super::sys::decode_oem(&buf),
                    };
                    let line = text.trim();
                    let ignored = [
                        "Need help? Check our homepage:",
                        "https://massgrave.dev",
                    ];
                    if line.is_empty() || line.starts_with("#<") || line.starts_with("<Objs") || ignored.iter().any(|prefix| line.starts_with(prefix)) {
                        continue;
                    }
                    let line = if is_err {
                        format!("[HATA] {line}")
                    } else {
                        line.to_string()
                    };
                    {
                        let mut c = collected.lock().unwrap();
                        c.push_str(&line);
                        c.push('\n');
                    }
                    log.raw(&line);
                }
            }
        }
    })
}

pub fn run_streaming(program: &str, raw_args: &str, enc: Enc, log: &Logger) -> (bool, String) {
    let mut cmd = Command::new(program);
    if !raw_args.is_empty() {
        cmd.raw_arg(raw_args);
    }
    cmd.stdin(Stdio::null())
        .stdout(Stdio::piped())
        .stderr(Stdio::piped())
        .creation_flags(CREATE_NO_WINDOW);

    let mut child = match cmd.spawn() {
        Ok(c) => c,
        Err(e) => {
            log.raw(&format!("[HATA] Process başlatılamadı: {e}"));
            return (false, e.to_string());
        }
    };
    let collected = Arc::new(Mutex::new(String::new()));
    let h1 = child
        .stdout
        .take()
        .map(|o| pump(o, enc, false, log.clone(), collected.clone()));
    let h2 = child
        .stderr
        .take()
        .map(|e| pump(e, enc, true, log.clone(), collected.clone()));
    let status = child.wait();
    if let Some(h) = h1 {
        let _ = h.join();
    }
    if let Some(h) = h2 {
        let _ = h.join();
    }
    let out = collected.lock().unwrap().clone();
    (status.map(|s| s.success()).unwrap_or(false), out)
}

pub fn spawn_detached(program: &str, raw_args: &str) {
    if program.trim().is_empty() {
        return;
    }
    let mut cmd = Command::new(program);
    if !raw_args.is_empty() {
        cmd.raw_arg(raw_args);
    }
    let _ = cmd.spawn();
}

pub fn run_powershell(script: &str, log: &Logger) -> (bool, String) {
    let full = format!(
        "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8;\n\
         $OutputEncoding = [System.Text.Encoding]::UTF8;\n\
         $ProgressPreference = 'SilentlyContinue';\n\
         {script}\n"
    );
    let bytes: Vec<u8> = full.encode_utf16().flat_map(|u| u.to_le_bytes()).collect();
    let encoded = STANDARD.encode(bytes);
    let args = format!(
        "-NoProfile -NonInteractive -ExecutionPolicy Bypass -OutputFormat Text -EncodedCommand {encoded}"
    );
    run_streaming("powershell.exe", &args, Enc::Utf8, log)
}
