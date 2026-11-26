namespace FootballConnect.Models;

public class Player
{
    public int PlayerId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Position { get; set; } = string.Empty;

    public int ClubId { get; set; }

    public Club Club { get; set; } = null!;

    public ICollection<Goal> Goals { get; set; }
        = new List<Goal>();
}
