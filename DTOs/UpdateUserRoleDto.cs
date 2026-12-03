using System.ComponentModel.DataAnnotations;

namespace FootballConnect.DTOs;

public class UpdateUserRoleDto
{
    [Required]
    public string Role { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? ClubId { get; set; }

    [Range(1, int.MaxValue)]
    public int? PlayerId { get; set; }
}
