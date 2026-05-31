"""
Generate minimal project.assets.json for VideoHub.Api
No PackageReference packages - all are HintPath direct references in csproj.
"""
import json
import os

PACKAGES_PATH = r"C:\Users\ASUS\.nuget\packages\\"
BACKEND_DIR = r"F:\代码\视频分发网站\backend"
RID_GRAPH = r"C:\Program Files\dotnet\sdk\8.0.101/PortableRuntimeIdentifierGraph.json"

core_path = os.path.join(BACKEND_DIR, "VideoHub.Core")
infra_path = os.path.join(BACKEND_DIR, "VideoHub.Infrastructure")
api_path = os.path.join(BACKEND_DIR, "VideoHub.Api")
api_obj = os.path.join(api_path, "obj")

# Generate clean assets with NO PackageReference packages, only project references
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
    "packageFolders": {PACKAGES_PATH: {}},
    "project": {
        "version": "1.0.0",
        "restore": {
            "projectUniqueName": os.path.join(api_path, "VideoHub.Api.csproj"),
            "projectName": "VideoHub.Api",
            "projectPath": os.path.join(api_path, "VideoHub.Api.csproj"),
            "packagesPath": PACKAGES_PATH,
            "outputPath": api_obj + "\\",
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
                        os.path.join(core_path, "VideoHub.Core.csproj"): {
                            "projectPath": os.path.join(core_path, "VideoHub.Core.csproj")
                        },
                        os.path.join(infra_path, "VideoHub.Infrastructure.csproj"): {
                            "projectPath": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")
                        }
                    }
                }
            },
            "warningProperties": {"warnAsError": ["NU1605"]}
        },
        "frameworks": {
            "net8.0": {
                "targetAlias": "net8.0",
                "imports": ["net461","net462","net47","net471","net472","net48","net481"],
                "assetTargetFallback": True,
                "warn": True,
                "frameworkReferences": {
                    "Microsoft.AspNetCore.App": {"privateAssets": "none"},
                    "Microsoft.NETCore.App": {"privateAssets": "all"}
                },
                "runtimeIdentifierGraphPath": RID_GRAPH,
                "projectReferences": {
                    os.path.join(core_path, "VideoHub.Core.csproj"): {
                        "projectPath": os.path.join(core_path, "VideoHub.Core.csproj")
                    },
                    os.path.join(infra_path, "VideoHub.Infrastructure.csproj"): {
                        "projectPath": os.path.join(infra_path, "VideoHub.Infrastructure.csproj")
                    }
                }
            }
        }
    }
}

with open(os.path.join(api_obj, "project.assets.json"), "w") as f:
    json.dump(assets, f, indent=2)

print("Generated VideoHub.Api/obj/project.assets.json (clean, no PackageReference packages)")
