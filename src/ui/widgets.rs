use fltk::{
    button::Button,
    enums::{Align, Color, Font, FrameType},
    frame::Frame,
    image::PngImage,
    prelude::*,
    text::{TextBuffer, TextDisplay, WrapMode},
    window::Window,
};

pub const PRIMARY: u32 = 0x2D6CDF;
pub const PRIMARY_HOVER: u32 = 0x1E4A9C;
pub const DANGER: u32 = 0xE02020;
pub const DANGER_HOVER: u32 = 0xA80000;

fn style(b: &mut Button, base: u32, pressed: u32) {
    b.set_frame(FrameType::RFlatBox);
    b.set_down_frame(FrameType::RFlatBox);
    b.set_color(Color::from_hex(base));
    b.set_selection_color(Color::from_hex(pressed));
    b.set_label_color(Color::White);
    b.set_label_font(Font::HelveticaBold);
    b.set_label_size(13);
    b.clear_visible_focus();
}

pub fn primary_button(x: i32, y: i32, w: i32, h: i32, label: &str) -> Button {
    let mut b = Button::new(x, y, w, h, None).with_label(label);
    style(&mut b, PRIMARY, PRIMARY_HOVER);
    b
}

pub fn danger_button(x: i32, y: i32, w: i32, h: i32, label: &str) -> Button {
    let mut b = Button::new(x, y, w, h, None).with_label(label);
    style(&mut b, DANGER, DANGER_HOVER);
    b
}

pub fn card(x: i32, y: i32, w: i32, h: i32, title: &str) {
    let mut f = Frame::new(x, y, w, h, None);
    f.set_frame(FrameType::RFlatBox);
    f.set_color(Color::White);
    if !title.is_empty() {
        let mut t = Frame::new(x + 20, y + 16, w - 40, 22, None)
            .with_label(title)
            .with_align(Align::Left | Align::Inside);
        t.set_label_font(Font::HelveticaBold);
        t.set_label_size(13);
        t.set_label_color(Color::from_hex(0x1A1A2E));
    }
}

pub fn log_view(x: i32, y: i32, w: i32, h: i32) -> TextDisplay {
    let mut d = TextDisplay::new(x, y, w, h, None);
    d.set_buffer(TextBuffer::default());
    d.set_frame(FrameType::FlatBox);
    d.set_color(Color::from_hex(0x1E1E28));
    d.set_text_color(Color::from_hex(0xD6D9E0));
    d.set_text_font(Font::Courier);
    d.set_text_size(12);
    d.wrap_mode(WrapMode::AtBounds, 0);
    d
}

pub fn append_log(d: &mut TextDisplay, s: &str) {
    if let Some(mut buf) = d.buffer() {
        buf.append(s);
        let n = buf.length();
        d.set_insert_position(n);
        d.show_insert_position();
    }
}

pub fn set_window_icon(win: &mut Window) {
    let icon_data = include_bytes!("../../assets/app_icon.png");

    if let Ok(icon) = PngImage::from_data(icon_data) {
        win.set_icon(Some(icon));
    }
}