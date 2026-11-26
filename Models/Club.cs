namespace FootballConnect.Models;

public class Club
{
    public int ClubId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public ICollection<Player> Players { get; set; }
        = new List<Player>();
}
