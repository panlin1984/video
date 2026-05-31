"""
Generate project.assets.json for DbCreator project.
Run with: python gen_dbcreator_assets.py
"""
import json, os

BACKEND = r"F:\代码\视频分发网站\backend"
core_path   = os.path.join(BACKEND, "VideoHub.Core")
infra_path  = os.path.join(BACKEND, "VideoHub.Infrastructure")
tool_dir    = os.path.join(BACKEND, "DbCreator")
tool_obj    = os.path.join(tool_dir, "obj")
os.makedirs(tool_obj, exist_ok=True)

PKGS = r"C:\Users\ASUS\.nuget\packages\\"

assets = {
    "version": 3,
    "targets": {
        "net8.0": {
            "VideoHub.Core/1.0.0": {
                "type": "project",
                "framework": ".NETCoreApp,Version=v8.0",
                "compile": {"bin/placeholder/VideoHub.Core.dll": {}},
                "runtime": {"bin/placeholder/VideoHub.Core.dll": {}}
            },
            "VideoHub.Infrastructure/1.0.0": {
                "type": "project",
                "framework": ".NETCoreApp,Version=v8.0",
                "compile": {"bin/placeholder/VideoHub.Infrastructure.dll": {}},
                "runtime": {"bin/placeholder/VideoHub.Infrastructure.dll": {}}
            }
        }
    },
    "libraries": {
        "VideoHub.Core/1.0.0": {
            "type": "project",
            "path": os.path.join(core_path, "VideoHub.Core.csproj"),
            "msbuildProject": os.path.join(core_path, "VideoHub.Core.csproj")
        },
        "VideoHub.Infrastructure/1.0.0": {
            "type": "project",
            "path": os.path.join(infra_path, "VideoHub.Infrastructure.csproj"),
            "msbuildProject": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")
        }
    },
    "projectFileDependencyGroups": {
        "net8.0": [
            "VideoHub.Core >= 1.0.0",
            "VideoHub.Infrastructure >= 1.0.0"
        ]
    },
    "packageFolders": {PKGS: {}},
    "project": {
        "version": "1.0.0",
        "restore": {
            "projectUniqueName": os.path.join(tool_dir, "DbCreator.csproj"),
            "projectName": "DbCreator",
            "projectPath": os.path.join(tool_dir, "DbCreator.csproj"),
            "packagesPath": PKGS,
            "outputPath": tool_obj + "\\",
            "projectStyle": "PackageReference",
            "configFilePaths": [],
            "originalTargetFrameworks": ["net8.0"],
            "sources": {},
            "frameworks": {
                "net8.0": {
                    "targetAlias": "net8.0",
                    "projectReferences": {
                        os.path.join(core_path, "VideoHub.Core.csproj"): {"projectPath": os.path.join(core_path, "VideoHub.Core.csproj")},
                        os.path.join(infra_path, "VideoHub.Infrastructure.csproj"): {"projectPath": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")}
                    }
                }
            }
        },
        "frameworks": {
            "net8.0": {
                "targetAlias": "net8.0",
                "frameworkReferences": {
                    "Microsoft.NETCore.App": {"privateAssets": "all"}
                },
                "projectReferences": {
                    os.path.join(core_path, "VideoHub.Core.csproj"): {"projectPath": os.path.join(core_path, "VideoHub.Core.csproj")},
                    os.path.join(infra_path, "VideoHub.Infrastructure.csproj"): {"projectPath": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")}
                }
            }
        }
    }
}

out = os.path.join(tool_obj, "project.assets.json")
with open(out, "w", encoding="utf-8") as f:
    json.dump(assets, f, indent=2)
print(f"Generated: {out}")
