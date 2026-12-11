use crate::config;
use aes::Aes256;
use base64::{engine::general_purpose::STANDARD, Engine as _};
use cbc::cipher::{block_padding::Pkcs7, BlockDecryptMut, KeyIvInit};

type Dec = cbc::Decryptor<Aes256>;

pub fn decrypt(cipher_b64: &str) -> Option<String> {
    let key = STANDARD.decode(config::AES_KEY_B64).ok()?;
    let data = STANDARD.decode(cipher_b64).ok()?;
    if data.len() < 32 {
        return None;
    }
    let (iv, ct) = data.split_at(16);
    let mut buf = ct.to_vec();
    let pt = Dec::new_from_slices(&key, iv)
        .ok()?
        .decrypt_padded_mut::<Pkcs7>(&mut buf)
        .ok()?;
    let s = String::from_utf8(pt.to_vec()).ok()?;
    Some(s.trim_start_matches('\u{feff}').to_string())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn mevcut_sifre_cozulebiliyor() {
        let pw = decrypt(crate::config::PASSWORD_CIPHER);
        assert!(pw.is_some(), "C# AesProtector ile uyumlu çözme başarısız");
        assert!(!pw.unwrap().is_empty());
    }
}
