# <summary>
# 创建 VideoHub 数据库（不依赖 EF Core Tools / dotnet-ef）
# 直接调用 AppDbContext.Database.EnsureCreatedAsync()
# 用法: python create_db.py
# </summary>

import subprocess, os, sys

DOTNET = "dotnet"
API_CSPROJ = r"F:\代码\视频分发网站\backend\VideoHub.Api\VideoHub.Api.csproj"
# 临时 C# 工具项目路径
TOOL_DIR = r"F:\代码\视频分发网站\backend\DbCreator"
TOOL_CSPROJ = os.path.join(TOOL_DIR, "DbCreator.csproj")
PROGRAM_CS = os.path.join(TOOL_DIR, "Program.cs")

# 1. 创建临时工具项目
os.makedirs(TOOL_DIR, exist_ok=True)

# 2. 写入 csproj（net8.0 控制台，引用 Infrastructure + 必要 DLL）
csproj_content = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>

  <ItemGroup>
    <!-- EF Core -->
    <Reference Include="Microsoft.EntityFrameworkCore">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.entityframeworkcore\8.0.22\lib\net8.0\Microsoft.EntityFrameworkCore.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <Reference Include="Microsoft.EntityFrameworkCore.Relational">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.entityframeworkcore.relational\8.0.22\lib\net8.0\Microsoft.EntityFrameworkCore.Relational.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <Reference Include="Microsoft.EntityFrameworkCore.SqlServer">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.entityframeworkcore.sqlserver\8.0.22\lib\net8.0\Microsoft.EntityFrameworkCore.SqlServer.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <Reference Include="Microsoft.EntityFrameworkCore.Abstractions">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.entityframeworkcore.abstractions\8.0.22\lib\net8.0\Microsoft.EntityFrameworkCore.Abstractions.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <!-- Config / DI -->
    <Reference Include="Microsoft.Extensions.Configuration.Abstractions">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.extensions.configuration.abstractions\8.0.0\lib\net8.0\Microsoft.Extensions.Configuration.Abstractions.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <Reference Include="Microsoft.Extensions.DependencyInjection.Abstractions">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.extensions.dependencyinjection.abstractions\8.0.0\lib\net8.0\Microsoft.Extensions.DependencyInjection.Abstractions.dll</HintPath>
      <Private>true</Private>
    </Reference>
    <Reference Include="Microsoft.Extensions.Logging.Abstractions">
      <HintPath>$(USERPROFILE)\.nuget\packages\microsoft.extensions.logging.abstractions\8.0.0\lib\net8.0\Microsoft.Extensions.Logging.Abstractions.dll</HintPath>
      <Private>true</Private>
    </Reference>
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\VideoHub.Core\VideoHub.Core.csproj" />
    <ProjectReference Include="..\VideoHub.Infrastructure\VideoHub.Infrastructure.csproj" />
  </ItemGroup>
</Project>
"""

# 3. 写入 Program.cs（读取 appsettings.json 连接字符串，调用 EnsureCreated）
program_content = """using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VideoHub.Infrastructure.Data;

// 读取 appsettings.json 获取连接字符串
var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddJsonFile("appsettings.Development.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var conn = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default not found in appsettings.json");

Console.WriteLine($"Connecting to: {conn}");

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(conn)
    .Options;

await using var db = new AppDbContext(options);
Console.WriteLine("Ensuring database is created...");
var created = await db.Database.EnsureCreatedAsync();
if (created)
    Console.WriteLine("✅ Database and all tables created successfully.");
else
    Console.WriteLine("ℹ️  Database already exists, no changes made.");

// List tables
var conn2 = db.Database.GetDbConnection();
await conn2.OpenAsync();
using var cmd = conn2.CreateCommand();
cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' ORDER BY TABLE_NAME";
using var reader = await cmd.ExecuteReaderAsync();
Console.WriteLine("\\nTables in database:");
while (await reader.ReadAsync())
    Console.WriteLine($"  - {reader.GetString(0)}");
"""

# 4. 写入文件
with open(TOOL_CSPROJ, "w") as f: f.write(csproj_content)
with open(PROGRAM_CS, "w") as f: f.write(program_content)

# 5. 复制 appsettings.json 到工具目录（以便读取连接字符串）
import shutil
for f in ["appsettings.json", "appsettings.Development.json"]:
    src = os.path.join(os.path.dirname(API_CSPROJ), f)
    if os.path.exists(src):
        shutil.copy(src, TOOL_DIR)
        print(f"Copied {f} -> {TOOL_DIR}")

# 6. 生成干净的 project.assets.json（和 VideoHub.Api 同样的方案）
import json

tool_obj = os.path.join(TOOL_DIR, "obj")
os.makedirs(tool_obj, exist_ok=True)

core_path = os.path.join(os.path.dirname(TOOL_DIR), "VideoHub.Core")
infra_path = os.path.join(os.path.dirname(TOOL_DIR), "VideoHub.Infrastructure")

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
    "packageFolders": {"C:\\Users\\ASUS\\.nuget\\packages\\": {}},
    "project": {
        "version": "1.0.0",
        "restore": {
            "projectUniqueName": os.path.join(TOOL_DIR, "DbCreator.csproj"),
            "projectName": "DbCreator",
            "projectPath": os.path.join(TOOL_DIR, "DbCreator.csproj"),
            "packagesPath": "C:\\Users\\ASUS\\.nuget\\packages\\",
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

with open(os.path.join(tool_obj, "project.assets.json"), "w") as f:
    json.dump(assets, f, indent=2)

print("Generated DbCreator/obj/project.assets.json")

# 7. 编译并运行
print("\\n--- Building DbCreator ---")
result = subprocess.run(
    [DOTNET, "build", TOOL_CSPROJ, "--no-restore"],
    cwd=TOOL_DIR, capture_output=True, text=True
)
print(result.stdout)
if result.returncode != 0:
    print("BUILD FAILED:")
    print(result.stderr)
    sys.exit(1)

print("\\n--- Running DbCreator ---")
result2 = subprocess.run(
    [DOTNET, "run", "--project", TOOL_CSPROJ, "--no-build"],
    cwd=TOOL_DIR, capture_output=True, text=True
)
print(result2.stdout)
if result2.returncode != 0:
    print("RUN FAILED:")
    print(result2.stderr)
    sys.exit(1)

print("\\nDone!")
