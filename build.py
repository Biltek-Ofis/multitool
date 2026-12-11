import os, sys, shutil
from dotenv import load_dotenv

load_dotenv()

def system2(cmd):
    exit_code = os.system(cmd)
    if exit_code != 0:
        sys.stderr.write(f"Error occurred when executing: `{cmd}`. Exiting.\n")
        sys.exit(-1)

def sign_windows(exe_name):
    pfx = os.getenv("SIGN_EXE_PFX_LOCATION")
    pa = os.getenv("SIGN_EXE_PFX_PASSWORD")
    if pfx and pa:
        # https://certera.com/kb/tutorial-guide-for-safenet-authentication-client-for-code-signing/
        print(f'Signing file {exe_name}')
        system2( f'signtool sign /f "{pfx}" /p "{pa}" /tr http://timestamp.digicert.com /td sha256 /fd sha256 {exe_name}')
    else:
        print('Not signed. Missing SIGN_EXE_PFX_LOCATION or SIGN_EXE_PFX_PASSWORD environment')

def build():
    system2("rustup toolchain install 1.77.2")
    system2("rustup target add x86_64-pc-windows-msvc i686-pc-windows-msvc --toolchain 1.77.2")
    print("Genel build basliyor...")
    system2("cargo +1.77.2 build --release --target x86_64-pc-windows-msvc")
    bit64target = "target/x86_64-pc-windows-msvc/release/biltek-multitool.exe"
    sign_windows(bit64target)
    shutil.copyfile(bit64target, "BiltekMultiTool.exe")
    print("32-Bit build basliyor...")
    system2("cargo +1.77.2 build --release --target i686-pc-windows-msvc")
    bit32target = "target/i686-pc-windows-msvc/release/biltek-multitool.exe"
    sign_windows(bit32target)
    shutil.copyfile(bit32target, "BiltekMultiTool32-Bit.exe")
if __name__ == "__main__":
    try:
        build()
    except Exception as e:
        raise e