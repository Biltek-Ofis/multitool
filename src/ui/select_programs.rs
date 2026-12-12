use super::widgets;
use crate::engine::meta::{Category, SharedMeta};
use fltk::{
    app,
    button::CheckButton,
    enums::Event,
    group::Scroll,
    prelude::*,
    window::Window,
};
use std::cell::RefCell;
use std::rc::Rc;

pub fn show(meta: &SharedMeta) {
    let entries: Vec<(String, bool)> = match meta.lock().unwrap().as_ref() {
        Some(m) => m
            .items(Category::Standart)
            .iter()
            .map(|i| (i.name.clone(), i.download))
            .collect(),
        None => return,
    };

    let list_h = (entries.len() as i32 * 28 + 10).clamp(60, 400);
    let mut win = Window::default()
        .with_size(400, list_h + 80)
        .with_label("Kurulacak Programları Seçin")
        .center_screen();
    win.make_modal(true);

    let mut checks: Vec<CheckButton> = Vec::new();
    let scroll = Scroll::new(15, 15, 370, list_h, None);
    for (i, (name, on)) in entries.iter().enumerate() {
        let mut c = CheckButton::new(20, 20 + i as i32 * 28, 340, 24, None).with_label(name);
        c.set_value(*on);
        checks.push(c);
    }
    scroll.end();

    let mut save = widgets::primary_button(140, list_h + 30, 120, 32, "Kaydet");
    let mut cancel = widgets::danger_button(270, list_h + 30, 115, 32, "İptal");
    win.end();

    let saved = Rc::new(RefCell::new(false));
    {
        let mut w = win.clone();
        let s = saved.clone();
        save.set_callback(move |_| {
            *s.borrow_mut() = true;
            w.hide();
        });
    }
    {
        let mut w = win.clone();
        cancel.set_callback(move |_| w.hide());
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

    if *saved.borrow() {
        if let Some(m) = meta.lock().unwrap().as_mut() {
            for (item, c) in m.items_mut(Category::Standart).iter_mut().zip(checks.iter()) {
                item.download = c.value();
            }
        }
    }
}
