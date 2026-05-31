import os
import urllib.request
import zipfile
import json

NUGET_BASE = "https://api.nuget.org/v3-flatcontainer"
CACHE_DIR = os.path.expanduser(r"~\.nuget\packages")

packages = [
    ("microsoft.aspnetcore.authentication.jwtbearer", "8.0.0"),
    ("bcrypt.net-next", "4.0.3"),
    ("microsoft.aspnetcore.openapi", "8.0.1"),
    # EF Core + SQL Server already in cache at 8.0.22
]

def download_and_extract(pkg_name, version):
    pkg_dir = os.path.join(CACHE_DIR, pkg_name, version)
    if os.path.exists(os.path.join(pkg_dir, f"{pkg_name}.nuspec")):
        print(f"  Already exists: {pkg_name} {version}")
        return True
    
    url = f"{NUGET_BASE}/{pkg_name}/{version}/{pkg_name}.{version}.nupkg"
    nupkg_path = f"/tmp/{pkg_name}.{version}.nupkg"
    
    print(f"  Downloading {pkg_name} {version}...")
    try:
        urllib.request.urlretrieve(url, nupkg_path)
        os.makedirs(pkg_dir, exist_ok=True)
        
        with zipfile.ZipFile(nupkg_path, 'r') as z:
            z.extractall(pkg_dir)
        
        print(f"  Extracted to {pkg_dir}")
        return True
    except Exception as e:
        print(f"  FAILED: {e}")
        return False

print("Downloading missing NuGet packages...")
for pkg_name, version in packages:
    download_and_extract(pkg_name, version)

print("\nDone!")
