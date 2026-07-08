import os, sys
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

if __name__ == "__main__":
    sign_windows("bin/Release/BiltekMultiTool.exe")
    sign_windows("bin/Confused/BiltekMultiTool.exe")