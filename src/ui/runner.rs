use super::{dialogs, select_programs};
use crate::engine::{logging::Logger, meta};
use crate::platform;
use fltk::{app, button::Button, prelude::*, text::TextDisplay};
use std::cell::{Cell, RefCell};
use std::rc::Rc;
use std::sync::{
    mpsc::{self, Sender},
    Mutex,
};
use std::thread;

pub enum Msg {
    Line(String),
    Done(u64),
    Popup(String, String),
    AskRestart,
    SelectPrograms,
}

pub struct TaskCtx {
    pub log: Logger,
    tx: Sender<Msg>,
    meta: meta::SharedMeta,
}

impl TaskCtx {
    pub fn meta(&self) -> Option<meta::Meta> {
        meta::ensure(&self.meta, &self.log)
    }
    pub fn popup(&self, title: &str, text: String) {
        let _ = self.tx.send(Msg::Popup(title.to_string(), text));
    }
    pub fn ask_restart(&self) {
        let _ = self.tx.send(Msg::AskRestart);
    }
    pub fn select_programs(&self) {
        let _ = self.tx.send(Msg::SelectPrograms);
    }
}

#[derive(Clone)]
pub struct Runner {
    tx: Sender<Msg>,
    active_buttons: Rc<RefCell<Vec<(u64, Button)>>>,
    next_task_id: Rc<Cell<u64>>,
    destroy_button: Rc<RefCell<Option<Button>>>,
    meta: meta::SharedMeta,
}

impl Runner {
    pub fn new(display: TextDisplay, meta: meta::SharedMeta) -> Runner {
        let (tx, rx) = mpsc::channel::<Msg>();
        let runner = Runner {
            tx,
            active_buttons: Rc::new(RefCell::new(Vec::new())),
            next_task_id: Rc::new(Cell::new(0)),
            destroy_button: Rc::new(RefCell::new(None)),
            meta,
        };
        let r = runner.clone();
        let mut display = display;
        app::add_timeout3(0.05, move |handle| {
            if display.was_deleted() {
                return;
            }
            while let Ok(m) = rx.try_recv() {
                r.handle(&mut display, m);
            }
            app::repeat_timeout3(0.05, handle);
        });
        runner
    }

    pub fn set_destroy_button(&self, b: &Button) {
        *self.destroy_button.borrow_mut() = Some(b.clone());
    }

    pub fn meta(&self) -> meta::SharedMeta {
        self.meta.clone()
    }

    pub fn is_busy(&self) -> bool {
        !self.active_buttons.borrow().is_empty()
    }

    pub fn spawn<F>(&self, active_button: Button, f: F)
    where
        F: FnOnce(&TaskCtx) + Send + 'static,
    {
        self.spawn_with_buttons(vec![active_button], f);
    }

    pub fn spawn_with_buttons<F>(&self, mut active_buttons: Vec<Button>, f: F)
    where
        F: FnOnce(&TaskCtx) + Send + 'static,
    {
        let id = self.next_task_id.get() + 1;
        self.next_task_id.set(id);

        for button in &mut active_buttons {
            button.deactivate();
            self.active_buttons.borrow_mut().push((id, button.clone()));
        }

        if let Some(button) = self.destroy_button.borrow_mut().as_mut() {
            if !button.was_deleted() {
                button.deactivate();
            }
        }

        let tx = self.tx.clone();
        let meta = self.meta.clone();

        thread::spawn(move || {
            let sink = Mutex::new(tx.clone());

            let log = Logger::new(move |s| {
                let _ = sink.lock().unwrap().send(Msg::Line(s));
            });

            let ctx = TaskCtx {
                log,
                tx: tx.clone(),
                meta,
            };

            let _ = std::panic::catch_unwind(
                std::panic::AssertUnwindSafe(|| f(&ctx))
            );

            let _ = tx.send(Msg::Done(id));
        });
    }

    fn handle(&self, display: &mut TextDisplay, m: Msg) {
        match m {
            Msg::Line(s) => super::widgets::append_log(display, &s),
            Msg::Done(id) => {
                let mut buttons = self.active_buttons.borrow_mut();

                let mut index = 0;

                while index < buttons.len() {
                    if buttons[index].0 == id {
                        let (_, mut button) = buttons.remove(index);

                        if !button.was_deleted() {
                            button.activate();
                        }
                    } else {
                        index += 1;
                    }
                }

                let no_tasks_running = buttons.is_empty();
                drop(buttons);

                if no_tasks_running {
                    if let Some(button) = self.destroy_button.borrow_mut().as_mut() {
                        if !button.was_deleted() {
                            button.activate();
                        }
                    }
                }
            }
            Msg::Popup(title, text) => dialogs::log_popup(&title, &text),
            Msg::AskRestart => {
                if dialogs::confirm(
                    "Yeniden Başlatma Gerekiyor",
                    "İşlem tamamlandı. Değişikliklerin uygulanması için bilgisayarın yeniden başlatılması gerekiyor.\n\nŞimdi yeniden başlatmak ister misiniz?",
                ) {
                    super::widgets::append_log(display, "Sistem yeniden başlatılıyor...\n");
                    platform::restart_computer();
                    app::quit();
                } else {
                    super::widgets::append_log(display, "Kullanıcı yeniden başlatmayı erteledi.\n");
                }
            }
            Msg::SelectPrograms => select_programs::show(&self.meta),
        }
    }
}
