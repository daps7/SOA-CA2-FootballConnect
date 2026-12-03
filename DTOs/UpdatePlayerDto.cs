using System.ComponentModel.DataAnnotations;

namespace FootballConnect.DTOs;

public class UpdatePlayerDto
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Position { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ClubId { get; set; }
}
