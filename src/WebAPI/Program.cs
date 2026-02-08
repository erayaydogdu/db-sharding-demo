using Microsoft.EntityFrameworkCore;
using WebAPI.Data.Contexts;
using WebAPI.Data.Factories;
using WebAPI.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Database Sharding API",
        Version = "v1",
        Description = "Demonstrates horizontal sharding with PostgreSQL and .NET 10"
    });
});

builder.Services.Configure<ShardConfiguration>(builder.Configuration.GetSection("Sharding"));

var shardConfig = builder.Configuration.GetSection("Sharding").Get<ShardConfiguration>();
var dataShards = shardConfig?.DataShards ?? new List<string>();

builder.Services.AddSingleton<IShardRouter, ShardRouter>();
builder.Services.AddSingleton<IDbContextFactory<ShardDbContext>>(sp =>
{
    var router = sp.GetRequiredService<IShardRouter>();
    return new ShardDbContextFactory(router, dataShards);
});

builder.Services.AddDbContext<MetadataDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Metadata")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
