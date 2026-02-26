using CatalogService.Application.Contracts;
using CatalogService.Application.Mapping;
using CatalogService.Application.Services;
using CatalogService.Infrastructure.Data;
using CatalogService.Infrastructure.Repositories;
using FastEndpoints;
using FastEndpoints.Swagger;
using Mapster;
using MapsterMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;

// ─── Bootstrap logger ───────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ─────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, cfg) =>
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext()
           .Enrich.WithProperty("ServiceName", "CatalogService")
           .WriteTo.Console()
           .WriteTo.Seq(ctx.Configuration["Seq:ServerUrl"] ?? "http://localhost:5341"));

    // ─── EF Core ─────────────────────────────────────────────────────────────
    builder.Services.AddDbContext<CatalogDbContext>(opts =>
        opts.UseSqlServer(
            builder.Configuration.GetConnectionString("CatalogDb"),
            sql => sql.EnableRetryOnFailure(3)));

    // ─── Repositories ─────────────────────────────────────────────────────────
    builder.Services.AddScoped<IProductRepository, ProductRepository>();
    builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
    builder.Services.AddScoped<ISubcategoryRepository, SubcategoryRepository>();

    // ─── Application Services ──────────────────────────────────────────────
    builder.Services.AddScoped<IProductService, ProductService>();
    builder.Services.AddScoped<ICategoryService, CategoryService>();
    builder.Services.AddScoped<ISubcategoryService, SubcategoryService>();

    // ─── Mapster ──────────────────────────────────────────────────────────
    var mapsterConfig = TypeAdapterConfig.GlobalSettings;
    CatalogMappingConfig.Register(mapsterConfig);
    builder.Services.AddSingleton(mapsterConfig);
    builder.Services.AddScoped<MapsterMapper.IMapper, MapsterMapper.ServiceMapper>();

    // ─── JWT Auth ──────────────────────────────────────────────────────────
    var jwtKey = builder.Configuration["Jwt:SigningKey"]
        ?? throw new InvalidOperationException("JWT signing key is not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            opts.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        });

    builder.Services.AddAuthorization();

    // ─── FastEndpoints ────────────────────────────────────────────────────
    builder.Services.AddFastEndpoints();
    builder.Services.SwaggerDocument(o =>
    {
        o.DocumentSettings = s =>
        {
            s.Title = "CatalogService API";
            s.Version = "v1";
            s.Description = "E-Shop-Engine Catalog Microservice";
        };
    });

    // ─── Health Checks ────────────────────────────────────────────────────
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<CatalogDbContext>("catalog-db");

    // ─── CORS (allow only from gateway — direct browser access blocked) ───
    builder.Services.AddCors(opts =>
        opts.AddDefaultPolicy(policy =>
            policy.WithOrigins(
                    builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? ["http://localhost:5000"])
                  .AllowAnyHeader()
                  .AllowAnyMethod()));

    // ─── Build ─────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ─── Auto-migrate on startup ──────────────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Database.MigrateAsync();
    }

    app.UseSerilogRequestLogging();
    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();

    app.UseFastEndpoints(c =>
    {
        c.Errors.UseProblemDetails();
        c.Endpoints.ShortNames = false;
    });

    if (app.Environment.IsDevelopment())
        app.UseSwaggerGen();

    app.MapHealthChecks("/health");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "CatalogService terminated unexpectedly");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

return 0;
