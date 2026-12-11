use std::sync::Arc;

#[derive(Clone)]
pub struct Logger {
    sink: Arc<dyn Fn(String) + Send + Sync>,
}

impl Logger {
    pub fn new<F: Fn(String) + Send + Sync + 'static>(f: F) -> Self {
        Logger { sink: Arc::new(f) }
    }

    pub fn null() -> Self {
        Logger::new(|_| {})
    }

    pub fn info(&self, msg: &str) {
        (self.sink)(format!("[{}] {}\n", crate::platform::local_time_hms(), msg));
    }

    pub fn raw(&self, msg: &str) {
        (self.sink)(format!("{}\n", msg));
    }
}
