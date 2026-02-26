using FastEndpoints;
using IdentityService.Domain.Entities;
using IdentityService.Models.Requests;
using IdentityService.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Endpoints.Admin;

// IDN-010: GET /api/identity/admin/users
public class GetUsersAdminEndpoint(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/identity/admin/users");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        int page     = Query<int>("page", isRequired: false) is > 0 and var p ? p : 1;
        int pageSize = Query<int>("pageSize", isRequired: false) is > 0 and var ps ? ps : 20;

        var query = userManager.Users.OrderBy(u => u.Email);
        var total = await query.CountAsync(ct);
        var users = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var items = new List<UserAdminResponse>();
        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            items.Add(new UserAdminResponse(u.Id, u.Email!, u.FirstName, u.LastName, u.EmailConfirmed, u.LockoutEnabled, u.CreatedAt, roles.ToList()));
        }

        await SendOkAsync(new PagedUsersResponse(items, total, page, pageSize), ct);
    }
}

// IDN-011: GET /api/identity/admin/users/{id}
public class GetUserByIdAdminEndpoint(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/identity/admin/users/{id}");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id   = Route<string>("id");
        var user = await userManager.FindByIdAsync(id!);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        var roles = await userManager.GetRolesAsync(user);
        await SendOkAsync(new UserAdminResponse(user.Id, user.Email!, user.FirstName, user.LastName, user.EmailConfirmed, user.LockoutEnabled, user.CreatedAt, roles.ToList()), ct);
    }
}

// IDN-012: POST /api/identity/admin/users
public class CreateUserAdminEndpoint(UserManager<AppUser> userManager) : Endpoint<CreateUserRequest>
{
    public override void Configure()
    {
        Post("/api/identity/admin/users");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CreateUserRequest req, CancellationToken ct)
    {
        var user = new AppUser
        {
            UserName  = req.Email,
            Email     = req.Email,
            FirstName = req.FirstName,
            LastName  = req.LastName,
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) AddError(e.Description);
            await SendErrorsAsync(400, ct);
            return;
        }

        foreach (var role in req.Roles)
            await userManager.AddToRoleAsync(user, role);

        var roles = await userManager.GetRolesAsync(user);
        await SendCreatedAtAsync<GetUserByIdAdminEndpoint>(new { id = user.Id },
            new UserAdminResponse(user.Id, user.Email!, user.FirstName, user.LastName, true, false, user.CreatedAt, roles.ToList()),
            cancellation: ct);
    }
}

// IDN-013: PUT /api/identity/admin/users/{id}
public class UpdateUserAdminEndpoint(UserManager<AppUser> userManager) : Endpoint<UpdateUserRequest>
{
    public override void Configure()
    {
        Put("/api/identity/admin/users/{id}");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(UpdateUserRequest req, CancellationToken ct)
    {
        var id   = Route<string>("id");
        var user = await userManager.FindByIdAsync(id!);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        user.FirstName     = req.FirstName;
        user.LastName      = req.LastName;
        user.PhoneNumber   = req.PhoneNumber;
        user.LockoutEnabled = req.LockoutEnabled;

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

// IDN-014: DELETE /api/identity/admin/users/{id}
public class DeleteUserAdminEndpoint(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/identity/admin/users/{id}");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id   = Route<string>("id");
        var user = await userManager.FindByIdAsync(id!);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        await userManager.DeleteAsync(user);
        await SendNoContentAsync(ct);
    }
}

// IDN-015: POST /api/identity/admin/users/{id}/roles — assign role
public class AssignRoleEndpoint(UserManager<AppUser> userManager) : Endpoint<AssignRoleRequest>
{
    public override void Configure()
    {
        Post("/api/identity/admin/users/{id}/roles");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(AssignRoleRequest req, CancellationToken ct)
    {
        var id   = Route<string>("id");
        var user = await userManager.FindByIdAsync(id!);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        if (!await userManager.IsInRoleAsync(user, req.Role))
            await userManager.AddToRoleAsync(user, req.Role);

        await SendNoContentAsync(ct);
    }
}

// IDN-016: DELETE /api/identity/admin/users/{id}/roles/{role} — remove role
public class RemoveRoleEndpoint(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/identity/admin/users/{id}/roles/{role}");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id   = Route<string>("id");
        var role = Route<string>("role");
        var user = await userManager.FindByIdAsync(id!);
        if (user is null) { await SendNotFoundAsync(ct); return; }

        await userManager.RemoveFromRoleAsync(user, role!);
        await SendNoContentAsync(ct);
    }
}

// IDN-017: GET /api/identity/admin/roles
public class GetRolesAdminEndpoint(RoleManager<IdentityRole> roleManager) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/identity/admin/roles");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var roles = await roleManager.Roles.Select(r => r.Name).ToListAsync(ct);
        await SendOkAsync(roles, ct);
    }
}

// IDN-018: POST /api/identity/admin/roles
public class CreateRoleAdminEndpoint(RoleManager<IdentityRole> roleManager) : Endpoint<CreateRoleRequest>
{
    public override void Configure()
    {
        Post("/api/identity/admin/roles");
        Roles("Administrators");
        Description(d => d.WithTags("Identity:Admin"));
    }

    public override async Task HandleAsync(CreateRoleRequest req, CancellationToken ct)
    {
        if (await roleManager.RoleExistsAsync(req.Name))
        {
            AddError("Role already exists.");
            await SendErrorsAsync(409, ct);
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole(req.Name));
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) AddError(e.Description);
            await SendErrorsAsync(400, ct);
            return;
        }

        await SendCreatedAtAsync<GetRolesAdminEndpoint>(null, new { name = req.Name }, cancellation: ct);
    }
}
