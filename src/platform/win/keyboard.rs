use std::sync::atomic::{AtomicBool, AtomicIsize, Ordering};
use windows_sys::Win32::Foundation::{LPARAM, LRESULT, WPARAM};
use windows_sys::Win32::System::LibraryLoader::GetModuleHandleW;
use windows_sys::Win32::System::Threading::GetCurrentProcessId;
use windows_sys::Win32::UI::WindowsAndMessaging::{
    CallNextHookEx, GetForegroundWindow, GetWindowThreadProcessId, SetWindowsHookExW,
    UnhookWindowsHookEx, KBDLLHOOKSTRUCT, WH_KEYBOARD_LL,
};

const WM_KEYDOWN: u32 = 0x0100;
const WM_KEYUP: u32 = 0x0101;
const WM_SYSKEYDOWN: u32 = 0x0104;
const WM_SYSKEYUP: u32 = 0x0105;
const VK_RETURN: u32 = 0x0D;
const VK_LWIN: u32 = 0x5B;
const VK_RWIN: u32 = 0x5C;
const LLKHF_EXTENDED: u32 = 0x01;

const VK_SHIFT: u32 = 0x10;
const VK_CONTROL: u32 = 0x11;
const VK_MENU: u32 = 0x12;

const VK_LSHIFT: usize = 0xA0;
const VK_RSHIFT: usize = 0xA1;
const VK_LCONTROL: usize = 0xA2;
const VK_RCONTROL: usize = 0xA3;
const VK_LMENU: usize = 0xA4;
const VK_RMENU: usize = 0xA5;

const SCANCODE_RSHIFT: u32 = 0x36;

pub const NUMPAD_ENTER: usize = 256;

#[allow(clippy::declare_interior_mutable_const)]
const OFF: AtomicBool = AtomicBool::new(false);
static STATE: [AtomicBool; 257] = [OFF; 257];
static HOOK: AtomicIsize = AtomicIsize::new(0);

fn our_app_is_foreground() -> bool {
    unsafe {
        let mut pid: u32 = 0;
        GetWindowThreadProcessId(GetForegroundWindow(), &mut pid);
        pid == GetCurrentProcessId()
    }
}

unsafe extern "system" fn hook_proc(code: i32, wparam: WPARAM, lparam: LPARAM) -> LRESULT {
    if code >= 0 {
        let kb = &*(lparam as *const KBDLLHOOKSTRUCT);

        let msg = wparam as u32;
        let down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
        let up = msg == WM_KEYUP || msg == WM_SYSKEYUP;

        let vk = kb.vkCode;

        let idx = match vk {
            VK_SHIFT => {
                if kb.scanCode == SCANCODE_RSHIFT {
                    VK_RSHIFT
                } else {
                    VK_LSHIFT
                }
            }
            VK_CONTROL => {
                if (kb.flags & LLKHF_EXTENDED) != 0 {
                    VK_RCONTROL
                } else {
                    VK_LCONTROL
                }
            }
            VK_MENU => {
                if (kb.flags & LLKHF_EXTENDED) != 0 {
                    VK_RMENU
                } else {
                    VK_LMENU
                }
            }
            VK_RETURN if (kb.flags & LLKHF_EXTENDED) != 0 => NUMPAD_ENTER,
            _ => (vk & 0xFF) as usize,
        };

        let ours = our_app_is_foreground();

        if up {
            STATE[idx].store(false, Ordering::Relaxed);
        } else if down && ours {
            STATE[idx].store(true, Ordering::Relaxed);
        }

        if ours && (vk == VK_LWIN || vk == VK_RWIN) && (down || up) {
            return 1;
        }
    }

    CallNextHookEx(0, code, wparam, lparam)
}

pub fn install() {
    if HOOK.load(Ordering::SeqCst) != 0 {
        return;
    }
    for s in STATE.iter() {
        s.store(false, Ordering::Relaxed);
    }
    unsafe {
        let h = SetWindowsHookExW(
            WH_KEYBOARD_LL,
            Some(hook_proc),
            GetModuleHandleW(std::ptr::null()),
            0,
        );
        HOOK.store(h, Ordering::SeqCst);
    }
}

pub fn uninstall() {
    let h = HOOK.swap(0, Ordering::SeqCst);
    if h != 0 {
        unsafe {
            UnhookWindowsHookEx(h);
        }
    }
}

pub fn is_down(code: usize) -> bool {
    code < STATE.len() && STATE[code].load(Ordering::Relaxed)
}
