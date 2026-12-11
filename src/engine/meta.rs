use crate::config;
use crate::engine::{download, logging::Logger};
use serde::Deserialize;
use std::sync::{Arc, Mutex};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Category {
    Standart,
    RemoteDesktop,
    Test,
    Nvidia,
    Amd,
    #[allow(dead_code)]
    Intel,
}

fn default_true() -> bool {
    true
}

#[derive(Debug, Clone, Default, Deserialize)]
pub struct DownloadItem {
    #[serde(rename = "Type", default)]
    kind: String,
    #[serde(rename = "RequireAdmin", default)]
    #[allow(dead_code)]
    pub require_admin: bool,
    #[serde(rename = "DownloadUrl", default)]
    download_url: String,
    #[serde(rename = "Arguments", default)]
    arguments: String,
    #[serde(rename = "InstalledLocation", default)]
    installed_location: String,
    #[serde(rename = "RunAfterInstall", default)]
    pub run_after_install: bool,
    #[serde(rename = "Name", default)]
    pub name: String,
    #[serde(skip_deserializing, default = "default_true")]
    pub download: bool,
}

impl DownloadItem {
    pub fn kind(&self) -> &str {
        self.kind.trim()
    }
    pub fn url(&self) -> &str {
        self.download_url.trim()
    }
    pub fn arguments(&self) -> &str {
        self.arguments.trim()
    }
    pub fn installed_location(&self) -> &str {
        self.installed_location.trim()
    }
}

#[derive(Debug, Clone, Default, Deserialize)]
pub struct DownloadList {
    #[serde(rename = "Item", default)]
    pub items: Vec<DownloadItem>,
}

#[derive(Debug, Clone, Default, Deserialize)]
pub struct Programs {
    #[serde(rename = "Downloads", default)]
    pub downloads: DownloadList,
}

#[derive(Debug, Clone, Default, Deserialize)]
pub struct Meta {
    #[serde(rename = "Version", default)]
    pub version: String,
    #[serde(rename = "Standart", default)]
    pub standart: Programs,
    #[serde(rename = "RemoteDesktop", default)]
    pub remote_desktop: Programs,
    #[serde(rename = "Test", default)]
    pub test: Programs,
    #[serde(rename = "NVIDIA", default)]
    pub nvidia: Programs,
    #[serde(rename = "AMD", default)]
    pub amd: Programs,
    #[serde(rename = "INTEL", default)]
    pub intel: Programs,
}

impl Meta {
    fn programs(&self, c: Category) -> &Programs {
        match c {
            Category::Standart => &self.standart,
            Category::RemoteDesktop => &self.remote_desktop,
            Category::Test => &self.test,
            Category::Nvidia => &self.nvidia,
            Category::Amd => &self.amd,
            Category::Intel => &self.intel,
        }
    }
    pub fn items(&self, c: Category) -> &[DownloadItem] {
        &self.programs(c).downloads.items
    }
    pub fn items_mut(&mut self, c: Category) -> &mut Vec<DownloadItem> {
        match c {
            Category::Standart => &mut self.standart.downloads.items,
            Category::RemoteDesktop => &mut self.remote_desktop.downloads.items,
            Category::Test => &mut self.test.downloads.items,
            Category::Nvidia => &mut self.nvidia.downloads.items,
            Category::Amd => &mut self.amd.downloads.items,
            Category::Intel => &mut self.intel.downloads.items,
        }
    }
}

pub type SharedMeta = Arc<Mutex<Option<Meta>>>;

pub fn fetch() -> Result<Meta, String> {
    let url = format!("{}?v={}", config::META_URL, crate::util::random_u32());
    let body = download::get_string(&url)?;
    let body = body.trim_start_matches('\u{feff}');
    quick_xml::de::from_str::<Meta>(body).map_err(|e| format!("meta.xml okunamadı: {e}"))
}

pub fn ensure(shared: &SharedMeta, log: &Logger) -> Option<Meta> {
    if let Some(m) = shared.lock().unwrap().as_ref() {
        return Some(m.clone());
    }
    match fetch() {
        Ok(m) => {
            *shared.lock().unwrap() = Some(m.clone());
            Some(m)
        }
        Err(e) => {
            log.info("Programlar indirilemedi. İnternet bağlantınızı kontrol edin.");
            log.info(&e);
            None
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn meta_xml_okunuyor() {
        let xml = r#"<?xml version="1.0" encoding="utf-8"?>
<Root>
  <Version>1.0.0.15</Version>
  <Standart><Downloads>
    <Item><Type>run</Type><RequireAdmin>true</RequireAdmin>
      <DownloadUrl> https://x/y_%b.exe </DownloadUrl><Arguments>/S</Arguments>
      <InstalledLocation></InstalledLocation><RunAfterInstall>true</RunAfterInstall><Name>Deneme</Name></Item>
    <Item><Type>desktop</Type><DownloadUrl>https://x/z.exe</DownloadUrl><Name>Z</Name></Item>
  </Downloads></Standart>
  <NVIDIA><Downloads><Item><Type>run</Type><DownloadUrl>https://x/n.exe</DownloadUrl></Item></Downloads></NVIDIA>
</Root>"#;
        let m: Meta = quick_xml::de::from_str(xml).unwrap();
        assert_eq!(m.version, "1.0.0.15");
        let it = m.items(Category::Standart);
        assert_eq!(it.len(), 2);
        assert_eq!(it[0].url(), "https://x/y_%b.exe");
        assert!(it[0].run_after_install && it[0].download);
        assert_eq!(m.items(Category::Nvidia).len(), 1);
        assert_eq!(m.items(Category::Amd).len(), 0);
    }
}
