using Microsoft.AspNetCore.Identity;

namespace IdentityService.Domain.Entities;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? Zip { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
