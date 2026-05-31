"""
Use standalone nuget.exe to install all required packages with dependencies,
then copy all DLLs to the VideoHub.Api output directory.
"""
import subprocess, os, shutil, sys

NUGET_EXE = r"C:\Users\ASUS\.nuget\packages\nuget.exe"
PACKAGES = r"C:\Users\ASUS\.nuget\packages"
OUTPUT = r"F:\代码\视频分发网站\backend\VideoHub.Api\bin\Debug\net8.0"
SOURCE = "https://api.nuget.org/v3/index.json"

# All packages we need (including transitive deps that HintPath doesn't cover)
# Format: (package_id, version)
PACKAGES_TO_INSTALL = [
    # Runtime deps of Microsoft.EntityFrameworkCore.SqlServer 8.0.22
    ("Microsoft.EntityFrameworkCore", "8.0.22"),
    ("Microsoft.EntityFrameworkCore.Relational", "8.0.22"),
    ("Microsoft.EntityFrameworkCore.SqlServer", "8.0.22"),
    ("Microsoft.EntityFrameworkCore.Abstractions", "8.0.22"),
    # Runtime deps of Microsoft.Data.SqlClient
    ("Microsoft.Data.SqlClient", "5.2.0"),
    # Runtime deps of JwtBearer
    ("Microsoft.AspNetCore.Authentication.JwtBearer", "8.0.0"),
    ("System.IdentityModel.Tokens.Jwt", "7.7.1"),
    # BCrypt
    ("BCrypt.Net-Next", "4.0.3"),
]

def install_package(pkg_id, version):
    """Install package using nuget.exe (automatically resolves dependencies)"""
    result = subprocess.run(
        [NUGET_EXE, "install", pkg_id,
         "-Version", version,
         "-OutputDirectory", PACKAGES,
         "-Source", SOURCE],
        capture_output=True, text=True
    )
    if result.returncode != 0:
        print(f"  WARNING: Failed to install {pkg_id}/{version}")
        print(f"  {result.stderr}")
    else:
        # Check what was installed
        for line in result.stdout.strip().split("\n"):
            if "Successfully installed" in line or "Already installed" in line:
                print(f"  {line.strip()}")

def copy_all_dlls():
    """Copy all relevant DLLs from packages to output directory"""
    count = 0
    # Frameworks to consider (in priority order)
    frameworks = ["net8.0", "net6.0", "netstandard2.1", "netstandard2.0"]

    # Walk through all packages
    for pkg_name in os.listdir(PACKAGES):
        pkg_dir = os.path.join(PACKAGES, pkg_name)
        if not os.path.isdir(pkg_dir):
            continue
        # Skip our custom files
        if pkg_name.endswith(".nupkg") or pkg_name.endswith(".zip"):
            continue

        for ver in os.listdir(pkg_dir):
            ver_dir = os.path.join(pkg_dir, ver)
            if not os.path.isdir(ver_dir):
                continue

            # 1. Copy from runtimes/win/lib/{tf}/ (highest priority, platform-specific)
            for tf in frameworks:
                rt_dir = os.path.join(ver_dir, "runtimes", "win", "lib", tf)
                if os.path.isdir(rt_dir):
                    for f in os.listdir(rt_dir):
                        if f.endswith(".dll"):
                            dst = os.path.join(OUTPUT, f)
                            if not os.path.exists(dst):  # Don't overwrite existing
                                shutil.copy2(os.path.join(rt_dir, f), dst)
                                count += 1

            # 2. Copy from runtimes/win-x64/native/ (native DLLs)
            native_dir = os.path.join(ver_dir, "runtimes", "win-x64", "native")
            if os.path.isdir(native_dir):
                for f in os.listdir(native_dir):
                    if f.endswith(".dll"):
                        dst = os.path.join(OUTPUT, f)
                        if not os.path.exists(dst):
                            shutil.copy2(os.path.join(native_dir, f), dst)
                            count += 1

            # 3. Copy from lib/{tf}/ (fallback)
            for tf in frameworks:
                lib_dir = os.path.join(ver_dir, "lib", tf)
                if os.path.isdir(lib_dir):
                    for f in os.listdir(lib_dir):
                        if f.endswith(".dll"):
                            dst = os.path.join(OUTPUT, f)
                            if not os.path.exists(dst):  # Don't overwrite runtime-specific
                                shutil.copy2(os.path.join(lib_dir, f), dst)
                                count += 1

    return count

def main():
    os.makedirs(OUTPUT, exist_ok=True)

    print("=== Installing NuGet packages ===")
    for pkg_id, version in PACKAGES_TO_INSTALL:
        print(f"\nInstalling {pkg_id}/{version}...")
        install_package(pkg_id, version)

    print("\n=== Copying DLLs to output directory ===")
    count = copy_all_dlls()
    print(f"\nCopied {count} DLLs to {OUTPUT}")
    print("Done!")

if __name__ == "__main__":
    main()
