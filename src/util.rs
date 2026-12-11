use std::time::{SystemTime, UNIX_EPOCH};

pub fn random_u32() -> u32 {
    let n = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.subsec_nanos() ^ (d.as_secs() as u32).rotate_left(13))
        .unwrap_or(12345);
    let mut x = n | 1;
    x ^= x << 13;
    x ^= x >> 17;
    x ^= x << 5;
    x
}
