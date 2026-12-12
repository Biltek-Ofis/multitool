import os, sys, shutil, argparse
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

def make_parser():
    parser = argparse.ArgumentParser(description='Build script.')
    parser.add_argument(
        '--run',
        action='store_true',
        help='Uygulamayı direk calıştırır (Yönetici Mod Gerekir)'
    )
    parser.add_argument(
        '--x64',
        action='store_true',
        help='Sadece 64-Bit buildi başlat'
    )
    parser.add_argument(
        '--x32',
        action='store_true',
        help='Sadece 32-Bit buildi başlat'
    )
    parser.add_argument(
        '--all',
        action='store_true',
        help='Tüm buildleri başlat'
    )
    return parser

def build():
    parser = make_parser()
    args = parser.parse_args()

    if not args.run and not args.all and not args.x64 and not args.x32:
        parser.print_help(sys.stderr)
        return
    
    system2("rustup toolchain install 1.77.2")
    system2("rustup target add x86_64-pc-windows-msvc i686-pc-windows-msvc --toolchain 1.77.2")
    if args.run:
        system2("cargo run")
        return
    if not args.x64 and not args.x32:
        args.all = True
    if args.x64 or args.all:
        print("64-Bit build basliyor...")
        system2("cargo +1.77.2 build --release --target x86_64-pc-windows-msvc")
        bit64target = "target/x86_64-pc-windows-msvc/release/biltek-multitool.exe"
        sign_windows(bit64target)
        shutil.copyfile(bit64target, "BiltekMultiTool.exe")
    if args.x32 or args.all:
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