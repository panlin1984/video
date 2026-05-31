"""
Resolve and copy all transitive dependencies for VideoHub.Api at runtime.

This script reads the NuGet package .nuspec files to determine dependencies,
then copies all required DLLs from the NuGet packages cache to the output directory.
"""

import xml.etree.ElementTree as ET
import os, shutil, sys

PACKAGES = r"C:\Users\ASUS\.nuget\packages"
OUTPUT = r"F:\代码\视频分发网站\backend\VideoHub.Api\bin\Debug\net8.0"

# Known dependencies we need to resolve (package_id, version, target_framework)
# These are the RUNTIME dependencies needed by our HintPath-referenced DLLs
SEED_PACKAGES = [
    ("Microsoft.Data.SqlClient", "5.2.0", "net8.0"),
    ("Microsoft.EntityFrameworkCore.SqlServer", "8.0.22", "net8.0"),
    ("Microsoft.AspNetCore.Authentication.JwtBearer", "8.0.0", "net8.0"),
    ("BCrypt.Net-Next", "4.0.3", "net6.0"),
]

def normalize_id(pkg_id):
    return pkg_id.lower()

def get_nuspec_path(pkg_id, version):
    nuspec = os.path.join(PACKAGES, pkg_id.lower(), version, f"{pkg_id}.nuspec")
    if os.path.exists(nuspec):
        return nuspec
    # Try with lowercase name
    nuspec2 = os.path.join(PACKAGES, pkg_id.lower(), version, f"{pkg_id.lower()}.nuspec")
    if os.path.exists(nuspec2):
        return nuspec2
    return None

def get_dependencies(pkg_id, version, target_framework):
    """Extract dependency groups for a given target framework from .nuspec"""
    deps = []
    nuspec = get_nuspec_path(pkg_id, version)
    if not nuspec:
        return deps

    try:
        tree = ET.parse(nuspec)
    except ET.ParseError:
        return deps

    root = tree.getroot()
    ns = {"n": "http://schemas.microsoft.com/packaging/2013/05/nuspec"}

    # Find the best matching dependency group
    for group in root.findall(".//n:dependencies/n:group", ns):
        tf = group.get("targetFramework", "")
        if tf == target_framework:
            for dep in group.findall("n:dependency", ns):
                deps.append((dep.get("id"), dep.get("version")))
            break

    return deps

def copy_dlls(pkg_id, version, target_framework):
    """Copy all DLLs from package lib/{tf} and runtimes/win/lib/{tf} to output"""
    pkg_dir = os.path.join(PACKAGES, pkg_id.lower(), version)
    if not os.path.isdir(pkg_dir):
        return 0

    count = 0
    # 1. lib/{tf}/*.dll
    lib_dir = os.path.join(pkg_dir, "lib", target_framework)
    if os.path.isdir(lib_dir):
        for f in os.listdir(lib_dir):
            if f.endswith(".dll"):
                dst = os.path.join(OUTPUT, f)
                if not os.path.exists(dst):
                    shutil.copy2(os.path.join(lib_dir, f), dst)
                    count += 1

    # 2. runtimes/win/lib/{tf}/*.dll (runtime-specific, overrides lib)
    rt_dir = os.path.join(pkg_dir, "runtimes", "win", "lib", target_framework)
    if os.path.isdir(rt_dir):
        for f in os.listdir(rt_dir):
            if f.endswith(".dll"):
                dst = os.path.join(OUTPUT, f)
                shutil.copy2(os.path.join(rt_dir, f), dst)
                count += 1

    # 3. runtimes/win-x64/native/*.dll (native DLLs like SNI)
    native_dir = os.path.join(pkg_dir, "runtimes", "win-x64", "native")
    if os.path.isdir(native_dir):
        for f in os.listdir(native_dir):
            if f.endswith(".dll"):
                dst = os.path.join(OUTPUT, f)
                if not os.path.exists(dst):
                    shutil.copy2(os.path.join(native_dir, f), dst)
                    count += 1

    return count

def resolve_and_copy(pkg_id, version, target_framework, visited=None):
    """Recursively resolve dependencies and copy DLLs"""
    if visited is None:
        visited = set()

    key = (normalize_id(pkg_id), version, target_framework)
    if key in visited:
        return
    visited.add(key)

    print(f"  Processing: {pkg_id}/{version} ({target_framework})")
    count = copy_dlls(pkg_id, version, target_framework)
    if count > 0:
        print(f"    -> Copied {count} DLLs")

    # Recursively resolve dependencies
    deps = get_dependencies(pkg_id, version, target_framework)
    for dep_id, dep_ver in deps:
        # Skip exclude="Compile" deps that are runtime-only (they'll be found via other paths)
        resolve_and_copy(dep_id, dep_ver, target_framework, visited)

def main():
    print(f"Output directory: {OUTPUT}")
    print(f"Packages cache: {PACKAGES}")
    os.makedirs(OUTPUT, exist_ok=True)

    visited = set()
    for pkg_id, version, tf in SEED_PACKAGES:
        resolve_and_copy(pkg_id, version, tf, visited)

    print(f"\nDone! All dependencies resolved and copied.")

if __name__ == "__main__":
    main()
