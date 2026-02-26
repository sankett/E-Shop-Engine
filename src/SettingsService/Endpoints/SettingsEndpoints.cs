using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using SettingsService.Domain.Entities;
using SettingsService.Infrastructure.Data;
using SettingsService.Models.Requests;
using SettingsService.Models.Responses;
using System.Security.Claims;

namespace SettingsService.Endpoints;

// SET-001: GET /api/settings — public store settings
public class GetPublicSettingsEndpoint(SettingsDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/settings");
        AllowAnonymous();
        Description(d => d.WithTags("Settings"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var settings = await db.Settings.FirstOrDefaultAsync(ct);
        if (settings is null) { await SendNotFoundAsync(ct); return; }

        await SendOkAsync(new PublicSettingsResponse(
            settings.StoreName, settings.StoreDescription, settings.StoreEmail, settings.StorePhone,
            settings.LogoData != null && settings.LogoData.Length > 0,
            settings.Street, settings.City, settings.Zip, settings.Country), ct);
    }
}

// SET-002: GET /api/settings/admin — full settings (admin)
public class GetAdminSettingsEndpoint(SettingsDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/settings/admin");
        Roles("Administrators");
        Description(d => d.WithTags("Settings:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var settings = await db.Settings.FirstOrDefaultAsync(ct);
        if (settings is null) { await SendNotFoundAsync(ct); return; }

        await SendOkAsync(SettingsMapper.MapAdmin(settings), ct);
    }
}

// SET-003: PUT /api/settings/admin — update settings (admin)
public class UpdateSettingsEndpoint(SettingsDbContext db) : Endpoint<UpdateSettingsRequest>
{
    public override void Configure()
    {
        Put("/api/settings/admin");
        Roles("Administrators");
        Description(d => d.WithTags("Settings:Admin"));
    }

    public override async Task HandleAsync(UpdateSettingsRequest req, CancellationToken ct)
    {
        var userId   = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var settings = await db.Settings.FirstOrDefaultAsync(ct);

        if (settings is null)
        {
            settings = new AppSettings { UpdatedAt = DateTime.UtcNow };
            db.Settings.Add(settings);
        }

        settings.StoreName        = req.StoreName;
        settings.StoreDescription = req.StoreDescription;
        settings.StoreEmail       = req.StoreEmail;
        settings.StorePhone       = req.StorePhone;
        settings.Street           = req.Street;
        settings.City             = req.City;
        settings.Zip              = req.Zip;
        settings.Country          = req.Country;
        settings.DefaultTaxRate   = req.DefaultTaxRate;
        settings.UpdatedAt        = DateTime.UtcNow;
        settings.UpdatedByUserId  = userId;

        await db.SaveChangesAsync(ct);
        await SendOkAsync(SettingsMapper.MapAdmin(settings), ct);
    }
}

// SET-004: GET /api/settings/logo — serve logo image (public)
public class GetLogoEndpoint(SettingsDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/settings/logo");
        AllowAnonymous();
        Description(d => d.WithTags("Settings"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var settings = await db.Settings.FirstOrDefaultAsync(ct);
        if (settings?.LogoData is null || settings.LogoData.Length == 0)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        HttpContext.Response.Headers.CacheControl = "public, max-age=3600";
        await SendBytesAsync(settings.LogoData, fileName: null,
            contentType: settings.LogoMimeType ?? "image/png", cancellation: ct);
    }
}

// SET-005: POST /api/settings/admin/logo — upload logo (admin)
public class UploadLogoEndpoint(SettingsDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/settings/admin/logo");
        Roles("Administrators");
        AllowFileUploads();
        Description(d => d.WithTags("Settings:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!Files.Any())
        {
            AddError("No file uploaded.");
            await SendErrorsAsync(400, ct);
            return;
        }

        var file = Files.First();
        if (!file.ContentType.StartsWith("image/"))
        {
            AddError("Only image files are allowed.");
            await SendErrorsAsync(400, ct);
            return;
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);

        var settings = await db.Settings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new AppSettings { StoreName = "E-Shop", UpdatedAt = DateTime.UtcNow };
            db.Settings.Add(settings);
        }

        settings.LogoData     = ms.ToArray();
        settings.LogoMimeType = file.ContentType;
        settings.UpdatedAt    = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        await SendNoContentAsync(ct);
    }
}

// ── Shared mapper ─────────────────────────────────────────────────────────────
file static class SettingsMapper
{
    public static AdminSettingsResponse MapAdmin(AppSettings s) =>
        new(s.Id, s.StoreName, s.StoreDescription, s.StoreEmail, s.StorePhone,
            s.LogoData != null && s.LogoData.Length > 0,
            s.LogoData != null ? "/api/settings/logo" : null,
            s.Street, s.City, s.Zip, s.Country, s.DefaultTaxRate, s.UpdatedAt, s.UpdatedByUserId);
}
