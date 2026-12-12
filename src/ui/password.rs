use super::{dialogs, widgets};
use crate::{config, engine::crypto, platform};
use fltk::{
    app,
    button::CheckButton,
    enums::{Align, CallbackTrigger, Event},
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
        .with_size(400, 150)
        .with_label("Şifre Girin")
        .center_screen();
    let _lbl = Frame::new(20, 22, 70, 30, None)
        .with_label("Şifre:")
        .with_align(Align::Left | Align::Inside);
    let mut secret = SecretInput::new(95, 22, 205, 30, None);
    let mut plain = Input::new(95, 22, 205, 30, None);
    plain.hide();
    let mut toggle = CheckButton::new(310, 22, 80, 30, None).with_label("Göster");
    let mut login = widgets::primary_button(290, 95, 90, 32, "Giriş Yap");
    win.end();

    {
        let (mut s, mut p) = (secret.clone(), plain.clone());
        toggle.set_callback(move |t| {
            if t.value() {
                p.set_value(&s.value());
                s.hide();
                p.show();
                let _ = p.take_focus();
            } else {
                s.set_value(&p.value());
                p.hide();
                s.show();
                let _ = s.take_focus();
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
