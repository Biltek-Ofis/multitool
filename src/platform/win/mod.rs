pub mod keyboard;
pub mod process;
pub mod registry;
pub mod scripts;
pub mod selfmgmt;
pub mod sys;
pub mod tweaks;

pub use process::{run_streaming, spawn_detached, Enc};
pub use selfmgmt::{app_name, apply_update, destroy, restart_computer, update_stage_path};
pub use sys::{desktop_dir, is_64bit_os, local_time_hms, os_build};
