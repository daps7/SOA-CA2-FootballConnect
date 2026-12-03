using Microsoft.AspNetCore.Identity;

namespace FootballConnect.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public int? ClubId { get; set; }

    public Club? Club { get; set; }

    public int? PlayerId { get; set; }

    public Player? Player { get; set; }
}
