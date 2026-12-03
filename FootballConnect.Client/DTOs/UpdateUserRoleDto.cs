using System.ComponentModel.DataAnnotations;

namespace FootballConnect.Client.DTOs;

public class UpdateUserRoleDto
{
    [Required]
    public string Role { get; set; } = "Player";

    [Range(1, int.MaxValue)]
    public int? ClubId { get; set; }

    [Range(1, int.MaxValue)]
    public int? PlayerId { get; set; }
}
