use crate::platform;
use super::widgets;
use fltk::{
    app,
    draw,
    enums::{Align, Color, Event, Font},
    prelude::*,
    widget::Widget,
    window::Window,
};
use std::cell::RefCell;
use std::rc::Rc;

const MOUSE_L: usize = 300;
const MOUSE_M: usize = 301;
const MOUSE_R: usize = 302;
const NUMPAD_ENTER: usize = 256;
const STATE_LEN: usize = 303;

struct Key {
    label: &'static str,
    code: usize,
    x: i32,
    y: i32,
    w: i32,
    h: i32,
}

enum It {
    K(&'static str, usize, i32),
    G(i32),
}

struct Builder {
    keys: Vec<Key>,
}

impl Builder {
    fn add(&mut self, label: &'static str, code: usize, x: i32, y: i32, w: i32, h: i32) {
        self.keys.push(Key { label, code, x, y, w, h });
    }
    fn row(&mut self, row: i32, items: &[It]) {
        let mut x = 0;
        for it in items {
            match *it {
                It::K(l, c, w) => {
                    self.add(l, c, x + 2, row * 60 + 6, w, 48);
                    x += w + 4;
                }
                It::G(w) => x += w + 4,
            }
        }
    }
    fn cell(&mut self, label: &'static str, code: usize, col: usize, row: i32) {
        let (cx, cw) = COLS[col];
        self.add(label, code, cx + (cw - 48) / 2, row * 60 + 6, 48, 48);
    }
}

const COLS: [(i32, i32); 6] = [(0, 750), (750, 60), (810, 52), (862, 52), (914, 52), (966, 52)];

fn build() -> Vec<Key> {
    use It::*;
    let mut b = Builder { keys: Vec::new() };

    b.row(0, &[
        K("ESC", 0x1B, 48), G(20),
        K("F1", 0x70, 48), K("F2", 0x71, 48), K("F3", 0x72, 48), K("F4", 0x73, 48), G(20),
        K("F5", 0x74, 48), K("F6", 0x75, 48), K("F7", 0x76, 48), K("F8", 0x77, 48), G(20),
        K("F9", 0x78, 48), K("F10", 0x79, 48), K("F11", 0x7A, 48), K("F12", 0x7B, 48),
    ]);
    b.row(1, &[
        K("\"", 0xC0, 48), K("1", 0x31, 48), K("2", 0x32, 48), K("3", 0x33, 48), K("4", 0x34, 48),
        K("5", 0x35, 48), K("6", 0x36, 48), K("7", 0x37, 48), K("8", 0x38, 48), K("9", 0x39, 48),
        K("0", 0x30, 48), K("*", 0xDF, 48), K("-", 0xBD, 48), K("←", 0x08, 65),
    ]);
    b.row(2, &[
        K("Tab", 0x09, 68), K("Q", 0x51, 48), K("W", 0x57, 48), K("E", 0x45, 48), K("R", 0x52, 48),
        K("T", 0x54, 48), K("Y", 0x59, 48), K("U", 0x55, 48), K("I", 0x49, 48), K("O", 0x4F, 48),
        K("P", 0x50, 48), K("Ğ", 0xDB, 48), K("Ü", 0xDD, 48), K(":", 0xBC, 48),
    ]);
    b.row(3, &[
        K("Caps Lock", 0x14, 88), K("A", 0x41, 48), K("S", 0x53, 48), K("D", 0x44, 48), K("F", 0x46, 48),
        K("G", 0x47, 48), K("H", 0x48, 48), K("J", 0x4A, 48), K("K", 0x4B, 48), K("L", 0x4C, 48),
        K("Ş", 0xBA, 48), K("İ", 0xDE, 48), K("Enter", 0x0D, 80),
    ]);
    b.row(4, &[
        K("SHIFT", 0xA0, 72), K("<", 0xE2, 48), K("Z", 0x5A, 48), K("X", 0x58, 48), K("C", 0x43, 48),
        K("V", 0x56, 48), K("B", 0x42, 48), K("N", 0x4E, 48), K("M", 0x4D, 48), K("Ö", 0xBF, 48),
        K("Ç", 0xDC, 48), K(".", 0xBE, 48), K("SHIFT", 0xA1, 96),
    ]);
    b.row(5, &[
        K("CTRL", 0xA2, 62), K("WIN", 0x5B, 62), K("ALT", 0xA4, 62), K("", 0x20, 348),
        K("ALT GR", 0xA5, 62), K("MENU", 0x5D, 62), K("CTRL", 0xA3, 62),
    ]);

    b.cell("PRT SC", 0x2C, 1, 0);
    b.cell("SCR LK", 0x91, 2, 0);
    b.cell("Pause", 0x13, 3, 0);
    b.cell("HOME", 0x24, 4, 0);
    b.cell("END", 0x23, 5, 0);

    b.cell("P-Up", 0x21, 1, 1);
    b.cell("NM LCK", 0x90, 2, 1);
    b.cell("/", 0x6F, 3, 1);
    b.cell("*", 0x6A, 4, 1);
    b.cell("-", 0x6D, 5, 1);

    b.cell("P-Down", 0x22, 1, 2);
    b.cell("7", 0x67, 2, 2);
    b.cell("8", 0x68, 3, 2);
    b.cell("9", 0x69, 4, 2);
    b.add("+", 0x6B, 966 + 2, 2 * 60 + 6, 48, 108);

    b.cell("Insert", 0x2D, 1, 3);
    b.cell("4", 0x64, 2, 3);
    b.cell("5", 0x65, 3, 3);
    b.cell("6", 0x66, 4, 3);

    b.cell("Delete", 0x2E, 1, 4);
    b.cell("1", 0x61, 2, 4);
    b.cell("2", 0x62, 3, 4);
    b.cell("3", 0x63, 4, 4);
    b.add("Enter", NUMPAD_ENTER, 966 + 2, 4 * 60 + 6, 48, 108);

    b.cell("↑", 0x26, 1, 5);
    b.add("0", 0x60, 810 + 2, 5 * 60 + 6, 100, 48);
    b.cell(".", 0x6E, 4, 5);

    b.add("", MOUSE_L, 226, 6 * 60 + 6, 76, 48);
    b.add("", MOUSE_M, 306, 6 * 60 + 6, 48, 48);
    b.add("", MOUSE_R, 358, 6 * 60 + 6, 76, 48);
    b.add("←", 0x25, 704, 6 * 60 + 6, 48, 48);
    b.add("↓", 0x28, 756, 6 * 60 + 6, 48, 48);
    b.add("→", 0x27, 808, 6 * 60 + 6, 48, 48);

    b.keys
}

struct State {
    pressed: Vec<bool>,
    ever: Vec<bool>,
}

pub fn open() {
    let keys = Rc::new(build());
    let state = Rc::new(RefCell::new(State {
        pressed: vec![false; STATE_LEN],
        ever: vec![false; STATE_LEN],
    }));

    let mut win = Window::default()
        .with_size(1018, 420)
        .with_label("Biltek Klavye & Mouse Test")
        .center_screen();
    let mut canvas = Widget::new(0, 0, 1018, 420, None);
    win.end();

    {
        let keys = keys.clone();
        let state = state.clone();
        canvas.draw(move |w| {
            draw::set_draw_color(Color::from_rgb(192, 192, 192));
            draw::draw_rectf(w.x(), w.y(), w.w(), w.h());
            let st = state.borrow();
            for k in keys.iter() {
                let (bg, fg) = if st.pressed[k.code] {
                    (Color::from_rgb(30, 144, 255), Color::Black)
                } else if st.ever[k.code] {
                    (Color::White, Color::Black)
                } else {
                    (Color::Black, Color::White)
                };
                draw::set_draw_color(bg);

                if k.w == k.h {
                    draw::draw_pie(w.x() + k.x, w.y() + k.y, k.w, k.h, 0.0, 360.0);
                } else {
                    draw::draw_rounded_rectf(w.x() + k.x, w.y() + k.y, k.w, k.h, 8);
                }
                draw::set_draw_color(fg);
                draw::set_font(Font::Helvetica, 12);
                draw::draw_text2(k.label, w.x() + k.x, w.y() + k.y, k.w, k.h, Align::Center);
            }
        });
    }
    {
        let state = state.clone();
        canvas.handle(move |w, ev| match ev {
            Event::Push | Event::Released => {
                let down = ev == Event::Push;
                let code = match app::event_mouse_button() {
                    app::MouseButton::Left => MOUSE_L,
                    app::MouseButton::Middle => MOUSE_M,
                    app::MouseButton::Right => MOUSE_R,
                    _ => return true,
                };
                {
                    let mut st = state.borrow_mut();
                    st.pressed[code] = down;
                    if down {
                        st.ever[code] = true;
                    }
                }
                w.redraw();
                true
            }
            _ => false,
        });
    }

    platform::keyboard::install();

    {
        let keys = keys.clone();
        let state = state.clone();
        let canvas = canvas.clone();
        app::add_timeout3(0.016, move |handle| {
            let mut c = canvas.clone();
            if c.was_deleted() {
                return;
            }
            let mut changed = false;
            {
                let mut st = state.borrow_mut();
                for k in keys.iter() {
                    if k.code >= MOUSE_L {
                        continue;
                    }
                    let down = platform::keyboard::is_down(k.code);
                    if st.pressed[k.code] != down {
                        st.pressed[k.code] = down;
                        if down {
                            st.ever[k.code] = true;
                        }
                        changed = true;
                    }
                }
            }
            if changed {
                c.redraw();
            }
            app::repeat_timeout3(0.016, handle);
        });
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
    platform::keyboard::uninstall();
}
