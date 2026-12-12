use super::{dialogs, gpu, keyboard_test, runner::Runner, widgets};
use crate::engine::{installer, meta::Category, meta::SharedMeta};
use crate::platform;
use fltk::{
    app,
    button::Button,
    enums::{Color, Event},
    prelude::*,
    window::Window,
};
use std::sync::Arc;

pub fn on_click<F>(btn: &mut Button, runner: &Runner, f: F)
where
    F: Fn(&super::runner::TaskCtx) + Send + Sync + 'static,
{
    let runner = runner.clone();
    let active_button = btn.clone();
    let f = Arc::new(f);

    btn.set_callback(move |_| {
        let f = f.clone();
        runner.spawn(active_button.clone(), move |ctx| f(ctx));
    });
}

pub fn run(meta: SharedMeta) {
    let mut win = Window::default()
        .with_size(1060, 500)
        .with_label("Biltek MultiTool")
        .center_screen();
    win.set_color(Color::from_hex(0xF3F4F6));

    let (x1, x2, x3) = (20, 355, 690);
    let (w1, w3) = (319, 350);
    let ch = 460;

    widgets::card(x1, 20, w1, ch, "KURULUM VE ARAÇLAR");
    widgets::card(x2, 20, w1, ch, "HATA ÇÖZÜMLERİ");
    widgets::card(x3, 20, w3, ch, "İŞLEM GÜNLÜĞÜ");

    let iw = w1 - 40;
    let step = 52;
    let top = 20 + 52;

    let bx = x1 + 20;
    let mut btn_gerekli = widgets::primary_button(bx, top, iw - 54, 42, "Gerekli Programlar && Ayarlar");
    let mut btn_sec = widgets::primary_button(bx + iw - 46, top, 46, 42, "Seç");
    let mut btn_win_office = widgets::primary_button(bx, top + step, iw, 42, "Windows / Office Etkinleştirme");
    let mut btn_remote = widgets::primary_button(bx, top + step * 2, iw, 42, "Uzak Bağlantı Programlarını Kur");
    let mut btn_gpu = widgets::primary_button(bx, top + step * 3, iw, 42, "Ekran Kartı Driverlarını Kur");
    let mut btn_test = widgets::primary_button(bx, top + step * 4, iw, 42, "Test Programlarını Kur");
    let mut btn_klavye = widgets::primary_button(bx, top + step * 5, iw, 42, "Klavye && Mouse Test Programını Aç");

    let bx2 = x2 + 20;
    let mut btn_konuk = widgets::primary_button(bx2, top, iw, 42, "Ağ Görmeme / Konuk Erişimi");
    let mut btn_yazici = widgets::primary_button(bx2, top + step, iw, 42, "Yazıcı Paylaşımı Düzeltme");
    let mut btn_eksik = widgets::primary_button(bx2, top + step * 2, iw, 42, "Windows Eksik Özellikleri Yükle");
    let mut btn_disk = widgets::primary_button(bx2, top + step * 3, iw - 92, 42, "SQL Disk Bölümü Ayarla");
    let mut btn_disk_kontrol = widgets::primary_button(bx2 + iw - 84, top + step * 3, 84, 42, "Kontrol Et");
    let mut btn_eski_menu = widgets::primary_button(bx2, top + step * 4, iw, 42, "Windows 11 Eski Sağ Tık Menüsü");
    let mut btn_yeni_menu = widgets::primary_button(bx2, top + step * 5, iw, 42, "Windows 11 Yeni Sağ Tık Menüsü");

    let log = widgets::log_view(x3 + 20, top, w3 - 40, 324);
    let mut btn_imha = widgets::danger_button(x3 + 20, 20 + ch - 20 - 42, w3 - 40, 42, "Programı İmha Et");

    win.end();

    let runner = Runner::new(log, meta);
    runner.set_destroy_button(&btn_imha);

    {
        let r = runner.clone();
        let buttons = vec![btn_gerekli.clone(), btn_sec.clone()];

        btn_gerekli.set_callback(move |_| {
            let buttons = buttons.clone();

            r.spawn_with_buttons(buttons, |ctx| {
                let log = &ctx.log;

                log.info("Program kurulumları başlatılıyor...");

                if let Some(meta) = ctx.meta() {
                    installer::install_category(&meta, Category::Standart, log);
                }

                log.info("Ayarlar Yapılıyor");
                platform::tweaks::enable_desktop_icons(log);
                platform::tweaks::apply_theme(log);

                log.info("Ağ ayarları Yapılıyor");
                platform::tweaks::network_settings(log);
            });
        });
    }
    on_click(&mut btn_sec, &runner, |ctx| {
        if ctx.meta().is_some() {
            ctx.select_programs();
        }
    });
    on_click(&mut btn_win_office, &runner, |ctx| platform::tweaks::win_office_activate(&ctx.log));
    on_click(&mut btn_remote, &runner, |ctx| {
        ctx.log.info("Uzak Bağlantı Programları kurulumu başlatılıyor...");
        if let Some(meta) = ctx.meta() {
            installer::install_category(&meta, Category::RemoteDesktop, &ctx.log);
        }
    });
    on_click(&mut btn_test, &runner, |ctx| {
        ctx.log.info("Test programları kurulumu başlatılıyor...");
        if let Some(meta) = ctx.meta() {
            installer::install_category(&meta, Category::Test, &ctx.log);
        }
    });
    {
        let meta = runner_meta(&runner);
        btn_gpu.set_callback(move |_| gpu::open(meta.clone()));
    }
    btn_klavye.set_callback(|_| keyboard_test::open());

    on_click(&mut btn_konuk, &runner, |ctx| platform::tweaks::fix_guest_access(&ctx.log));
    on_click(&mut btn_yazici, &runner, |ctx| {
        if let platform::tweaks::PrinterFix::NeedRestart = platform::tweaks::fix_printer(&ctx.log) {
            ctx.log.info("Bilgisayarı yeniden başlatmanız gerekiyor!");
            ctx.ask_restart();
        }
    });
    on_click(&mut btn_eksik, &runner, |ctx| platform::tweaks::install_missing_features(&ctx.log));
    on_click(&mut btn_disk, &runner, |ctx| {
        if platform::tweaks::set_sql_disk(&ctx.log) {
            ctx.ask_restart();
        }
    });
    on_click(&mut btn_disk_kontrol, &runner, |ctx| {
        match platform::tweaks::disk_sector_info(&ctx.log) {
            Some(out) => ctx.popup("İşlem Günlüğü", out),
            None => ctx.log.info("Disk bölümlemesi kontrolü başarısız."),
        }
    });
    on_click(&mut btn_eski_menu, &runner, |ctx| platform::tweaks::classic_context_menu(true, &ctx.log));
    on_click(&mut btn_yeni_menu, &runner, |ctx| platform::tweaks::classic_context_menu(false, &ctx.log));

    {
        let r = runner.clone();
        let active_button = btn_imha.clone();

        btn_imha.set_callback(move |_| {
            if r.is_busy() {
                return;
            }

            if dialogs::confirm(
                "İmha Et",
                "Programı imha etmek istediğinize emin misiniz?"
            ) {
                let button = active_button.clone();

                r.spawn(button, |_| {
                    platform::destroy();
                    std::process::exit(0);
                });
            }
        });
    }

    {
        let r = runner.clone();
        win.set_callback(move |_| {
            if app::event() == Event::Close && !r.is_busy() {
                app::quit();
            }
        });
    }
    widgets::set_window_icon(&mut win);
    win.show();
}

fn runner_meta(r: &Runner) -> SharedMeta {
    r.meta()
}
