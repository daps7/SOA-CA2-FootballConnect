using System.ComponentModel.DataAnnotations;

namespace FootballConnect.Client.DTOs;

public class CreatePlayerDto
{
    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Position { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a club.")]
    public int ClubId { get; set; }
}
