"""
Generate minimal project.assets.json files to allow --no-restore build.
This is needed because NuGet restore fails in the sandbox (PROGRAMDATA env var is null).
"""
import json
import os

PACKAGES_PATH = r"C:\Users\ASUS\.nuget\packages\\"
BACKEND_DIR = r"F:\代码\视频分发网站\backend"

RID_GRAPH = r"C:\Program Files\dotnet\sdk\8.0.101/PortableRuntimeIdentifierGraph.json"

FRAMEWORK_REF_ASPNET = {
    "Microsoft.AspNetCore.App": {"privateAssets": "none"},
    "Microsoft.NETCore.App": {"privateAssets": "all"}
}
FRAMEWORK_REF_NETCORE = {
    "Microsoft.NETCore.App": {"privateAssets": "all"}
}

IMPORTS = ["net461","net462","net47","net471","net472","net48","net481"]

def make_base_assets(project_name, project_path, output_path, packages=None, project_refs=None, is_web=False):
    """Generate a minimal project.assets.json"""
    
    framework_refs = FRAMEWORK_REF_ASPNET if is_web else FRAMEWORK_REF_NETCORE
    
    targets = {"net8.0": {}}
    libraries = {}
    dep_groups = {"net8.0": []}
    
    # Add project references
    if project_refs:
        for ref_name, ref_path in project_refs.items():
            key = f"{ref_name}/1.0.0"
            targets["net8.0"][key] = {
                "type": "project",
                "framework": ".NETCoreApp,Version=v8.0",
                "compile": {f"bin/placeholder/{ref_name}.dll": {}},
                "runtime": {f"bin/placeholder/{ref_name}.dll": {}}
            }
            libraries[key] = {
                "type": "project",
                "path": ref_path,
                "msbuildProject": ref_path
            }
            dep_groups["net8.0"].append(f"{ref_name} >= 1.0.0")
    
    # Add package references
    if packages:
        for pkg_name, pkg_version in packages.items():
            key = f"{pkg_name}/{pkg_version}"
            pkg_dir = os.path.join(PACKAGES_PATH, pkg_name.lower(), pkg_version)
            
            # Find DLLs in the package
            compile_dlls = {}
            runtime_dlls = {}
            lib_dir = os.path.join(pkg_dir, "lib", "net8.0")
            if os.path.exists(lib_dir):
                for f in os.listdir(lib_dir):
                    if f.endswith(".dll") and not f.endswith(".resources.dll"):
                        compile_dlls[f"lib/net8.0/{f}"] = {}
                        runtime_dlls[f"lib/net8.0/{f}"] = {}
            
            target_entry = {"type": "package"}
            if compile_dlls:
                target_entry["compile"] = compile_dlls
                target_entry["runtime"] = runtime_dlls
            
            targets["net8.0"][key] = target_entry
            
            libraries[key] = {
                "sha512": "",
                "type": "package",
                "path": f"{pkg_name.lower()}/{pkg_version}",
                "files": list(compile_dlls.keys())
            }
            dep_groups["net8.0"].append(f"{pkg_name} >= {pkg_version}")
    
    # Build framework refs
    framework_entry = {
        "targetAlias": "net8.0",
        "imports": IMPORTS,
        "assetTargetFallback": True,
        "warn": True,
        "frameworkReferences": framework_refs,
        "runtimeIdentifierGraphPath": RID_GRAPH
    }
    
    if project_refs:
        framework_entry["projectReferences"] = {
            v: {"projectPath": v} for v in project_refs.values()
        }
    
    assets = {
        "version": 3,
        "targets": targets,
        "libraries": libraries,
        "projectFileDependencyGroups": dep_groups,
        "packageFolders": {PACKAGES_PATH: {}},
        "project": {
            "version": "1.0.0",
            "restore": {
                "projectUniqueName": project_path,
                "projectName": project_name,
                "projectPath": project_path,
                "packagesPath": PACKAGES_PATH,
                "outputPath": output_path,
                "projectStyle": "PackageReference",
                "configFilePaths": [
                    r"C:\Users\ASUS\AppData\Roaming\NuGet\NuGet.Config"
                ],
                "originalTargetFrameworks": ["net8.0"],
                "sources": {"https://api.nuget.org/v3/index.json": {}},
                "frameworks": {
                    "net8.0": {
                        "targetAlias": "net8.0",
                        "projectReferences": {
                            v: {"projectPath": v} for v in (project_refs or {}).values()
                        }
                    }
                },
                "warningProperties": {"warnAsError": ["NU1605"]}
            },
            "frameworks": {
                "net8.0": framework_entry
            }
        }
    }
    
    return assets

# 1. VideoHub.Core (no packages, no project refs)
core_path = os.path.join(BACKEND_DIR, "VideoHub.Core")
core_obj = os.path.join(core_path, "obj")
os.makedirs(core_obj, exist_ok=True)

core_assets = make_base_assets(
    "VideoHub.Core",
    os.path.join(core_path, "VideoHub.Core.csproj"),
    core_obj + "\\",
    packages={},
    project_refs=None,
    is_web=False
)
with open(os.path.join(core_obj, "project.assets.json"), "w") as f:
    json.dump(core_assets, f, indent=2)
print("Generated VideoHub.Core/obj/project.assets.json")

# 2. VideoHub.Infrastructure (EF Core, BCrypt, refs Core)
infra_path = os.path.join(BACKEND_DIR, "VideoHub.Infrastructure")
infra_obj = os.path.join(infra_path, "obj")
os.makedirs(infra_obj, exist_ok=True)

infra_assets = make_base_assets(
    "VideoHub.Infrastructure",
    os.path.join(infra_path, "VideoHub.Infrastructure.csproj"),
    infra_obj + "\\",
    packages={
        "Microsoft.EntityFrameworkCore.SqlServer": "8.0.22",
        "Microsoft.EntityFrameworkCore.Tools": "8.0.22",
        "Microsoft.EntityFrameworkCore.Design": "8.0.22",
        "BCrypt.Net-Next": "4.0.3",
    },
    project_refs={
        "VideoHub.Core": os.path.join(core_path, "VideoHub.Core.csproj")
    },
    is_web=False
)
with open(os.path.join(infra_obj, "project.assets.json"), "w") as f:
    json.dump(infra_assets, f, indent=2)
print("Generated VideoHub.Infrastructure/obj/project.assets.json")

# 3. VideoHub.Api (JWT Bearer, SignalR, Swagger, refs Core + Infrastructure)
api_path = os.path.join(BACKEND_DIR, "VideoHub.Api")
api_obj = os.path.join(api_path, "obj")
os.makedirs(api_obj, exist_ok=True)

api_assets = make_base_assets(
    "VideoHub.Api",
    os.path.join(api_path, "VideoHub.Api.csproj"),
    api_obj + "\\",
    packages={
        "Microsoft.AspNetCore.OpenApi": "8.0.1",
        "Swashbuckle.AspNetCore": "6.4.0",
        "Microsoft.AspNetCore.Authentication.JwtBearer": "8.0.0",
        "Microsoft.EntityFrameworkCore.Design": "8.0.22",
    },
    project_refs={
        "VideoHub.Core": os.path.join(core_path, "VideoHub.Core.csproj"),
        "VideoHub.Infrastructure": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")
    },
    is_web=True
)
with open(os.path.join(api_obj, "project.assets.json"), "w") as f:
    json.dump(api_assets, f, indent=2)
print("Generated VideoHub.Api/obj/project.assets.json")

# Also need to create .props and .targets lock files
for proj_name, proj_obj in [
    ("VideoHub.Core", core_obj),
    ("VideoHub.Infrastructure", infra_obj), 
    ("VideoHub.Api", api_obj)
]:
    lock_data = {
        "version": 3,
        "targets": {},
        "packageFolders": {PACKAGES_PATH: {}}
    }
    # Don't create these - they might cause issues

print("\nDone! Now try: dotnet build --no-restore")
