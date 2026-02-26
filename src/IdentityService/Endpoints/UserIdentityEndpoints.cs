using FastEndpoints;
using IdentityService.Application.Services;
using IdentityService.Domain.Entities;
using IdentityService.Models.Requests;
using IdentityService.Models.Responses;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace IdentityService.Endpoints;

// IDN-001: POST /api/identity/register
public class RegisterEndpoint(UserManager<AppUser> userManager) : Endpoint<RegisterRequest>
{
    public override void Configure()
    {
        Post("/api/identity/register");
        AllowAnonymous();
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        var user = new AppUser
        {
            UserName  = req.Email,
            Email     = req.Email,
            FirstName = req.FirstName,
            LastName  = req.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                AddError(error.Description);
            await SendErrorsAsync(400, ct);
            return;
        }

        await userManager.AddToRoleAsync(user, "Members");
        await SendAsync(new { message = "Registration successful." }, 201, ct);
    }
}

// IDN-002: POST /api/identity/login
public class LoginEndpoint(UserManager<AppUser> userManager, TokenService tokenService) : Endpoint<LoginRequest>
{
    public override void Configure()
    {
        Post("/api/identity/login");
        AllowAnonymous();
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user is null || !await userManager.CheckPasswordAsync(user, req.Password))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var tokens = await tokenService.CreateTokensAsync(user);

        // Set refresh token as HttpOnly cookie
        HttpContext.Response.Cookies.Append("refreshToken", tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure   = true,
            SameSite = SameSiteMode.Strict,
            Expires  = DateTimeOffset.UtcNow.AddDays(7)
        });

        await SendOkAsync(new { tokens.AccessToken, tokens.ExpiresAt }, ct);
    }
}

// IDN-003: POST /api/identity/refresh-token
public class RefreshTokenEndpoint(TokenService tokenService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/identity/refresh-token");
        AllowAnonymous();
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var refreshToken = HttpContext.Request.Cookies["refreshToken"];
        if (string.IsNullOrEmpty(refreshToken))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var tokens = await tokenService.RefreshAsync(refreshToken);
        if (tokens is null)
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        HttpContext.Response.Cookies.Append("refreshToken", tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure   = true,
            SameSite = SameSiteMode.Strict,
            Expires  = DateTimeOffset.UtcNow.AddDays(7)
        });

        await SendOkAsync(new { tokens.AccessToken, tokens.ExpiresAt }, ct);
    }
}

// IDN-004: POST /api/identity/logout
public class LogoutEndpoint(TokenService tokenService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/identity/logout");
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var refreshToken = HttpContext.Request.Cookies["refreshToken"];
        if (!string.IsNullOrEmpty(refreshToken))
            await tokenService.RevokeAsync(refreshToken);

        HttpContext.Response.Cookies.Delete("refreshToken");
        await SendNoContentAsync(ct);
    }
}

// IDN-005: GET /api/identity/profile
public class GetProfileEndpoint(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/identity/profile");
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        var roles = await userManager.GetRolesAsync(user);
        await SendOkAsync(new UserProfileResponse(user.Id, user.Email!, user.FirstName, user.LastName,
            user.Street, user.City, user.Zip, user.PhoneNumber, roles.ToList()), ct);
    }
}

// IDN-006: PUT /api/identity/profile
public class UpdateProfileEndpoint(UserManager<AppUser> userManager) : Endpoint<UpdateProfileRequest>
{
    public override void Configure()
    {
        Put("/api/identity/profile");
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(UpdateProfileRequest req, CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        user.FirstName   = req.FirstName;
        user.LastName    = req.LastName;
        user.Street      = req.Street;
        user.City        = req.City;
        user.Zip         = req.Zip;
        user.PhoneNumber = req.PhoneNumber;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) AddError(e.Description);
            await SendErrorsAsync(400, ct);
            return;
        }
        await SendNoContentAsync(ct);
    }
}

// IDN-007: POST /api/identity/change-password
public class ChangePasswordEndpoint(UserManager<AppUser> userManager) : Endpoint<ChangePasswordRequest>
{
    public override void Configure()
    {
        Post("/api/identity/change-password");
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(ChangePasswordRequest req, CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var user   = await userManager.FindByIdAsync(userId);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        var result = await userManager.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) AddError(e.Description);
            await SendErrorsAsync(400, ct);
            return;
        }
        await SendNoContentAsync(ct);
    }
}

// IDN-008: POST /api/identity/forgot-password
public class ForgotPasswordEndpoint(UserManager<AppUser> userManager) : Endpoint<ForgotPasswordRequest>
{
    public override void Configure()
    {
        Post("/api/identity/forgot-password");
        AllowAnonymous();
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(ForgotPasswordRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user is not null)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            // TODO: send email with reset link containing token
            // E.g.: emailService.SendPasswordReset(user.Email, token)
        }
        // Always return 200 to avoid email enumeration
        await SendOkAsync(new { message = "If that email exists, a reset link has been sent." }, ct);
    }
}

// IDN-009: POST /api/identity/reset-password
public class ResetPasswordEndpoint(UserManager<AppUser> userManager) : Endpoint<ResetPasswordRequest>
{
    public override void Configure()
    {
        Post("/api/identity/reset-password");
        AllowAnonymous();
        Description(d => d.WithTags("Identity"));
    }

    public override async Task HandleAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user is null) { await SendOkAsync(new { message = "Password reset complete." }, ct); return; }

        var result = await userManager.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) AddError(e.Description);
            await SendErrorsAsync(400, ct);
            return;
        }
        await SendOkAsync(new { message = "Password reset complete." }, ct);
    }
}
