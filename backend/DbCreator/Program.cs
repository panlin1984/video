using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VideoHub.Infrastructure.Data;

// Build configuration from appsettings files
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile("appsettings.Development.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var conn = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default not found in appsettings.json");

Console.WriteLine($"Connection string: {conn}");
Console.WriteLine("Ensuring database and all tables are created...");

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(conn)
    .Options;

await using var db = new AppDbContext(options);

var created = await db.Database.EnsureCreatedAsync();
if (created)
    Console.WriteLine("✅ Database and all tables created successfully.");
else
    Console.WriteLine("ℹ️  Database already exists, no changes made.");

// List tables
var conn2 = db.Database.GetDbConnection();
await conn2.OpenAsync();
using var cmd = conn2.CreateCommand();
cmd.CommandText = """
    SELECT TABLE_NAME
    FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_TYPE = 'BASE TABLE'
    ORDER BY TABLE_NAME
    """;
using var reader = await cmd.ExecuteReaderAsync();
Console.WriteLine("\nTables in VideoHub database:");
while (await reader.ReadAsync())
    Console.WriteLine($"  - {reader.GetString(0)}");

Console.WriteLine("\nDone!");
