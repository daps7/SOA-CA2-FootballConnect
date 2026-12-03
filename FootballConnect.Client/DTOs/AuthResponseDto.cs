namespace FootballConnect.Client.DTOs;

public class AuthResponseDto
{
    public string UserId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime Expiration { get; set; }
    public IEnumerable<string> Roles { get; set; } = [];
    public int? ClubId { get; set; }
    public int? PlayerId { get; set; }
}
