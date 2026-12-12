use super::{dialogs, widgets};
use crate::{config, engine::crypto, platform};
use fltk::{
    app,
    button::Button,
    enums::{Align, CallbackTrigger, Color, Event, FrameType},
    frame::Frame,
    input::{Input, SecretInput},
    prelude::*,
    window::Window,
};
use std::cell::Cell;
use std::rc::Rc;

pub fn ask() -> bool {
    let ok = Rc::new(Cell::new(false));
    let wrong = Rc::new(Cell::new(0u32));

    let mut win = Window::default()
        .with_size(440, 220)
        .with_label("Şifre Girin")
        .center_screen();

    win.set_color(Color::from_rgb(248, 249, 252));

    let mut title = Frame::new(30, 20, 380, 32, "Hoş Geldiniz");
    title.set_label_size(20);
    title.set_label_color(Color::from_rgb(35, 40, 50));
    title.set_align(Align::Left | Align::Inside);

    let mut subtitle = Frame::new(30, 52, 380, 22, "Devam etmek için şifreyi girin.");
    subtitle.set_label_size(13);
    subtitle.set_label_color(Color::from_rgb(120, 125, 135));
    subtitle.set_align(Align::Left | Align::Inside);

    let mut secret = SecretInput::new(30, 95, 340, 42, None);
    let mut plain = Input::new(30, 95, 340, 42, None);

    secret.set_frame(FrameType::FlatBox);
    secret.set_color(Color::White);
    secret.set_text_color(Color::from_rgb(40, 45, 55));
    secret.set_selection_color(Color::from_rgb(190, 205, 240));
    secret.set_text_size(15);

    plain.set_frame(FrameType::FlatBox);
    plain.set_color(Color::White);
    plain.set_text_color(Color::from_rgb(40, 45, 55));
    plain.set_selection_color(Color::from_rgb(190, 205, 240));
    plain.set_text_size(15);

    plain.hide();

    let mut eye = Button::new(370, 95, 40, 42, "◉");
    eye.set_frame(FrameType::FlatBox);
    eye.set_color(Color::White);
    eye.set_label_color(Color::from_rgb(110, 115, 125));
    eye.set_label_size(18);

    let mut login = widgets::primary_button(30, 160, 380, 42, "Giriş Yap");

    win.end();

    {
        let (mut s, mut p) = (secret.clone(), plain.clone());
        eye.set_callback(move |e| {
            if s.visible() {
                p.set_value(&s.value());
                s.hide();
                p.show();
                let _ = p.take_focus();
                e.set_label("◎");
            } else {
                s.set_value(&p.value());
                p.hide();
                s.show();
                let _ = s.take_focus();
                e.set_label("◉");
            }
        });
    }

    {
        let (s, p) = (secret.clone(), plain.clone());
        let (ok, wrong) = (ok.clone(), wrong.clone());
        let mut w = win.clone();

        login.set_callback(move |_| {
            let typed = if p.visible() { p.value() } else { s.value() };

            if typed.trim().is_empty() {
                dialogs::message("Şifre Hatalı", "Lütfen bir şifre girin!");
                return;
            }

            let expected = crypto::decrypt(config::PASSWORD_CIPHER);

            if expected.as_deref() == Some(typed.as_str()) {
                ok.set(true);
                w.hide();
            } else {
                wrong.set(wrong.get() + 1);
                dialogs::message("Şifre Hatalı", "Şifre yanlış!");

                if wrong.get() >= config::MAX_WRONG_PASSWORDS {
                    platform::destroy();
                    std::process::exit(0);
                }
            }
        });
    }

    for inp in [&mut secret as &mut dyn InputTrigger, &mut plain as &mut dyn InputTrigger] {
        inp.bind(login.clone());
    }

    win.set_callback(|w| {
        if app::event() == Event::Close {
            w.hide();
        }
    });

    widgets::set_window_icon(&mut win);

    win.show();
    let _ = secret.take_focus();

    while win.shown() {
        app::wait();
    }

    ok.get()
}

trait InputTrigger {
    fn bind(&mut self, target: fltk::button::Button);
}
impl InputTrigger for SecretInput {
    fn bind(&mut self, mut target: fltk::button::Button) {
        self.set_trigger(CallbackTrigger::EnterKey);
        self.set_callback(move |_| target.do_callback());
    }
}
impl InputTrigger for Input {
    fn bind(&mut self, mut target: fltk::button::Button) {
        self.set_trigger(CallbackTrigger::EnterKey);
        self.set_callback(move |_| target.do_callback());
    }
}
