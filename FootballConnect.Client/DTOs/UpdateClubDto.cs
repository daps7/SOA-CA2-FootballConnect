using System.ComponentModel.DataAnnotations;

namespace FootballConnect.Client.DTOs;

public class UpdateClubDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Location { get; set; } = string.Empty;
}
