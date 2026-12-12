use super::widgets;
use fltk::{
    app,
    enums::{Align, Event},
    frame::Frame,
    prelude::*,
    window::Window,
};
use std::cell::Cell;
use std::rc::Rc;

fn modal(title: &str, w: i32, h: i32) -> Window {
    let mut win = Window::default()
        .with_size(w, h)
        .with_label(title)
        .center_screen();
    win.make_modal(true);
    win
}

pub fn message(title: &str, text: &str) {
    let mut win = modal(title, 400, 150);
    let _f = Frame::new(20, 15, 360, 70, None)
        .with_label(text)
        .with_align(Align::Left | Align::Inside | Align::Wrap);
    let mut ok = widgets::primary_button(290, 100, 90, 32, "Tamam");
    win.end();
    {
        let mut w = win.clone();
        ok.set_callback(move |_| w.hide());
    }
    win.set_callback(|w| {
        if app::event() == Event::Close {
            w.hide();
        }
    });
    widgets::set_window_icon(&mut win);
    win.show();
    while win.shown() {
        app::wait();
    }
}

pub fn confirm(title: &str, text: &str) -> bool {
    let result = Rc::new(Cell::new(false));
    let mut win = modal(title, 400, 150);
    let _f = Frame::new(20, 15, 360, 70, None)
        .with_label(text)
        .with_align(Align::Left | Align::Inside | Align::Wrap);
    let mut yes = widgets::primary_button(190, 100, 90, 32, "Evet");
    let mut no = widgets::danger_button(290, 100, 90, 32, "Hayır");
    win.end();
    {
        let r = result.clone();
        let mut w = win.clone();
        yes.set_callback(move |_| {
            r.set(true);
            w.hide();
        });
    }
    {
        let mut w = win.clone();
        no.set_callback(move |_| w.hide());
    }
    win.set_callback(|w| {
        if app::event() == Event::Close {
            w.hide();
        }
    });
    widgets::set_window_icon(&mut win);
    win.show();
    while win.shown() {
        app::wait();
    }
    result.get()
}

pub fn log_popup(title: &str, text: &str) {
    let mut win = modal(title, 550, 550);
    let mut view = widgets::log_view(10, 10, 530, 530);
    win.end();
    widgets::append_log(&mut view, text);
    win.set_callback(|w| {
        if app::event() == Event::Close {
            w.hide();
        }
    });
    widgets::set_window_icon(&mut win);
    win.show();
    while win.shown() {
        app::wait();
    }
}
