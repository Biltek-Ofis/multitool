fn main() {
    #[cfg(windows)]
    {
        let mut res = winres::WindowsResource::new();
        if std::path::Path::new("assets/app_icon.ico").exists() {
            res.set_icon("assets/app_icon.ico");
        }
        res.set_manifest_file("assets/app.manifest");
        res.set("ProductName", "BiltekMultiTool");
        res.set("CompanyName", "Biltek Ofis ve Bilişim Sistemleri");
        res.set("FileDescription", "Biltek MultiTool");
        if let Err(e) = res.compile() {
            println!("cargo:warning=Windows kaynakları derlenemedi: {e}");
        }
    }
}
