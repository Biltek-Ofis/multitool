use super::{main_window::on_click, runner::Runner, widgets};
use crate::engine::{installer, meta::Category, meta::SharedMeta};
use fltk::{app, enums::Event, prelude::*, window::Window};

pub fn open(meta: SharedMeta) {
    let mut win = Window::default()
        .with_size(600, 400)
        .with_label("Ekran Kartı Driverlarını İndir")
        .center_screen();
    win.make_modal(true);

    widgets::card(20, 20, 250, 360, "");
    let mut nvidia = widgets::primary_button(40, 130, 210, 40, "NVIDIA Driverlarını İndir");
    let mut amd = widgets::primary_button(40, 190, 210, 40, "AMD Driverlarını İndir");

    widgets::card(286, 20, 294, 360, "İŞLEM GÜNLÜĞÜ");
    let log = widgets::log_view(306, 60, 254, 250);
    let mut cancel = widgets::danger_button(306, 322, 254, 42, "İptal");
    win.end();

    let runner = Runner::new(log, meta);
    runner.set_destroy_button(&cancel);

    on_click(&mut nvidia, &runner, |ctx| {
        ctx.log.info("Kurulum başlatılıyor...");
        if let Some(m) = ctx.meta() {
            installer::install_category(&m, Category::Nvidia, &ctx.log);
        }
    });
    on_click(&mut amd, &runner, |ctx| {
        ctx.log.info("Kurulum başlatılıyor...");
        if let Some(m) = ctx.meta() {
            installer::install_category(&m, Category::Amd, &ctx.log);
        }
    });
    {
        let mut w = win.clone();
        let r = runner.clone();

        cancel.set_callback(move |_| {
            if !r.is_busy() {
                w.hide();
            }
        });
    }
    {
        let r = runner.clone();

        win.set_callback(move |w| {
            if app::event() == Event::Close && !r.is_busy() {
                w.hide();
            }
        });
    }
    widgets::set_window_icon(&mut win);
    win.show();
    while win.shown() {
        app::wait();
    }
}
