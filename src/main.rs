#![cfg_attr(all(windows, not(debug_assertions)), windows_subsystem = "windows")]

mod config;
mod engine;
mod platform;
mod ui;
mod util;

use fltk::app;

fn main() {
    let app = app::App::default().with_scheme(app::Scheme::Gleam);
    ui::theme::apply();

    ui::updater::start();

    let meta: engine::meta::SharedMeta = Default::default();

    let allowed = cfg!(debug_assertions) || ui::password::ask();
    if allowed {
        ui::main_window::run(meta);
        let _ = app.run();
    }
}
