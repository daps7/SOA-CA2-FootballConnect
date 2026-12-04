using FootballConnect.Constants;
using FootballConnect.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Data;

public static class DatabaseSeeder
{
    private sealed record ClubDetails(string Key, string Name, string Location, string Venue,
        double Strength, string ManagerFirstName, string ManagerLastName, string? LegacyName = null);

    private static readonly ClubDetails[] League =
    [
        new("dundalk", "Dundalk FC", "Dundalk, Louth", "Oriel Park", 0.18, "Cormac", "Devlin"),
        new("drogheda", "Drogheda United", "Drogheda, Louth", "United Park", -0.22, "Declan", "Nolan", "Drogheda FC"),
        new("shamrock", "Shamrock Rovers", "Tallaght, Dublin", "Tallaght Stadium", 0.34, "Gavin", "Delaney"),
        new("bohemians", "Bohemians", "Phibsborough, Dublin", "Dalymount Park", 0.04, "Niall", "Quinn"),
        new("shelbourne", "Shelbourne", "Drumcondra, Dublin", "Tolka Park", 0.16, "Eoin", "Brennan"),
        new("stpatricks", "St Patrick's Athletic", "Inchicore, Dublin", "Richmond Park", 0.08, "Darren", "Keane"),
        new("derry", "Derry City", "Derry", "Brandywell Stadium", 0.20, "Kieran", "Doherty"),
        new("sligo", "Sligo Rovers", "Sligo", "The Showgrounds", -0.19, "Colm", "Scanlon"),
        new("galway", "Galway United", "Galway", "Eamonn Deacy Park", -0.08, "Rory", "Flaherty"),
        new("waterford", "Waterford FC", "Waterford", "Waterford Regional Sports Centre", -0.23, "Aidan", "Power")
    ];

    private static readonly string[] IrishFirstNames =
        ["Jack", "Daniel", "Ryan", "Adam", "Liam", "Sean", "Cian", "Oisin", "Finn", "Conor", "Luke", "Ronan", "Darragh", "Jamie", "Evan", "Rian", "Shane", "Cathal"];
    private static readonly string[] IrishLastNames =
        ["Murphy", "O'Connor", "Kelly", "Byrne", "Walsh", "Doyle", "Murray", "Gallagher", "Duffy", "Kennedy", "Moore", "Dunne", "Brophy", "Kavanagh", "Tierney", "Fitzgerald"];

    private static readonly (string FirstName, string LastName)[] InternationalNames =
    [
        ("Mateusz", "Kowalski"), ("Jakub", "Zielinski"), ("Piotr", "Wojcik"), ("Filip", "Mazur"),
        ("Tiago", "Pereira"), ("Joao", "Mendes"), ("Rui", "Costa"), ("Andre", "Sousa"),
        ("Hugo", "Martin"), ("Lucas", "Bernard"), ("Theo", "Petit"), ("Jules", "Durand"),
        ("Samuel", "Mensah"), ("Kwame", "Boateng"), ("Daniel", "Owusu"), ("Isaac", "Asare"),
        ("Amadou", "Diallo"), ("Moussa", "Camara"), ("Ibrahima", "Sow"), ("Mamadou", "Faye"),
        ("Oscar", "Lindberg"), ("Emil", "Nyberg"), ("Anton", "Ekstrom"), ("Isak", "Lund"),
        ("Alvaro", "Vega"), ("Diego", "Marin"), ("Javier", "Navarro"), ("Pablo", "Molina"),
        ("Marco", "Conti"), ("Davide", "Moretti"), ("Matteo", "Riva"), ("Luca", "Serra"),
        ("Alex", "Fraser"), ("Callum", "Reid"), ("Lewis", "Grant"), ("Ross", "Kerr"),
        ("Tomas", "Novak"), ("Jan", "Dvorak"), ("Petr", "Svoboda"), ("Adam", "Vesely")
    ];

    private static readonly (string Position, int Count)[] SquadPositions =
        [("Goalkeeper", 2), ("Defender", 8), ("Midfielder", 8), ("Striker", 4)];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var clubs = await SeedClubsAsync(db);
        var squads = await SeedPlayersAsync(db, clubs);
        await SeedMatchesAsync(db, clubs, squads);
        await SeedManagerAccountsAsync(users, configuration, clubs);

        await transaction.CommitAsync();
    }

    private static async Task<Club[]> SeedClubsAsync(ApplicationDbContext db)
    {
        var existing = await db.Clubs.OrderBy(club => club.ClubId).ToListAsync();
        var clubs = new Club[League.Length];
        for (var index = 0; index < League.Length; index++)
        {
            var details = League[index];
            var club = existing.Find(club => SameName(club.Name, details.Name))
                ?? existing.Find(club => SameName(club.Name, details.LegacyName));
            if (club is null)
            {
                club = new Club { Name = details.Name, Location = details.Location };
                db.Clubs.Add(club);
            }
            else if (SameName(club.Name, details.LegacyName))
            {
                club.Name = details.Name;
            }

            clubs[index] = club;
        }

        await db.SaveChangesAsync();
        return clubs;
    }

    private static async Task<Player[][]> SeedPlayersAsync(ApplicationDbContext db, Club[] clubs)
    {
        var random = new Random(4102);
        var irishNames = (from first in IrishFirstNames
                         from last in IrishLastNames
                         select (FirstName: first, LastName: last)).ToArray();
        random.Shuffle(irishNames);
        var internationalNames = InternationalNames.ToArray();
        random.Shuffle(internationalNames);

        var clubIds = clubs.Select(club => club.ClubId).ToArray();
        var existing = (await db.Players.Where(player => clubIds.Contains(player.ClubId))
            .OrderBy(player => player.PlayerId).ToListAsync()).ToLookup(player => player.ClubId);
        var positions = SquadPositions.SelectMany(group => Enumerable.Repeat(group.Position, group.Count)).ToArray();
        var squads = new Player[clubs.Length][];

        for (var index = 0; index < clubs.Length; index++)
        {
            var club = clubs[index];
            var names = irishNames.Skip(index * 18).Take(18)
                .Concat(internationalNames.Skip(index * 4).Take(4)).ToArray();
            random.Shuffle(names);

            var squad = new Player[positions.Length];
            for (var slot = 0; slot < positions.Length; slot++)
            {
                var name = names[slot];
                var player = existing[club.ClubId].FirstOrDefault(candidate =>
                    SameName(candidate.FirstName, name.FirstName) && SameName(candidate.LastName, name.LastName));
                if (player is null)
                {
                    player = new Player
                    {
                        FirstName = name.FirstName,
                        LastName = name.LastName,
                        Position = positions[slot],
                        Club = club
                    };
                    db.Players.Add(player);
                }

                squad[slot] = player;
            }

            squads[index] = squad;
        }

        await db.SaveChangesAsync();
        return squads;
    }

    private static async Task SeedMatchesAsync(ApplicationDbContext db, Club[] clubs, Player[][] squads)
    {
        var random = new Random(6104);
        var firstKickoff = new DateTime(2026, 7, 31, 19, 45, 0);
        const int roundsPerLeg = 9;
        var lastKickoff = firstKickoff.AddDays((4 * roundsPerLeg - 1) * 7 + 1);
        var existing = (await db.Matches
            .Where(match => match.MatchDate >= firstKickoff && match.MatchDate <= lastKickoff)
            .Select(match => new { match.HomeClubId, match.AwayClubId, match.MatchDate }).ToListAsync())
            .Select(match => (match.HomeClubId, match.AwayClubId, match.MatchDate)).ToHashSet();

        var rotation = Enumerable.Range(0, clubs.Length).ToArray();
        var rounds = new List<(int Home, int Away)[]>();
        for (var round = 0; round < roundsPerLeg; round++)
        {
            var pairings = new (int Home, int Away)[clubs.Length / 2];
            for (var pair = 0; pair < pairings.Length; pair++)
            {
                var first = rotation[pair];
                var second = rotation[rotation.Length - 1 - pair];
                pairings[pair] = (pair == 0 ? round % 2 == 0 : pair % 2 == 0)
                    ? (first, second)
                    : (second, first);
            }

            rounds.Add(pairings);
            var last = rotation[^1];
            Array.Copy(rotation, 1, rotation, 2, rotation.Length - 2);
            rotation[1] = last;
        }

        for (var leg = 0; leg < 4; leg++)
        {
            for (var round = 0; round < rounds.Count; round++)
            {
                for (var pair = 0; pair < rounds[round].Length; pair++)
                {
                    var (home, away) = rounds[round][pair];
                    if (leg % 2 == 1)
                    {
                        (home, away) = (away, home);
                    }

                    var kickoff = firstKickoff.AddDays((leg * roundsPerLeg + round) * 7 + (pair == 4 ? 1 : 0));
                    var match = new Match
                    {
                        HomeClub = clubs[home],
                        AwayClub = clubs[away],
                        MatchDate = kickoff,
                        Venue = League[home].Venue,
                        Status = leg < 2 ? MatchStatus.Completed : MatchStatus.Scheduled
                    };

                    if (match.Status == MatchStatus.Completed)
                    {
                        var strengthDifference = League[home].Strength - League[away].Strength;
                        AddGoals(match, clubs[home], squads[home], 1.65 + strengthDifference, random);
                        AddGoals(match, clubs[away], squads[away], 1.32 - strengthDifference, random);
                    }

                    // Generate the same random sequence even when a fixture already exists.
                    if (existing.Add((clubs[home].ClubId, clubs[away].ClubId, kickoff)))
                    {
                        db.Matches.Add(match);
                    }
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static void AddGoals(Match match, Club club, Player[] squad, double expectedGoals, Random random)
    {
        // A Poisson draw gives common low scores and the occasional high-scoring match.
        var threshold = Math.Exp(-expectedGoals);
        var probability = random.NextDouble();
        while (probability > threshold)
        {
            var scorer = random.Next(100) switch
            {
                < 32 => squad[18],
                < 70 => squad[random.Next(19, 22)],
                < 93 => squad[random.Next(10, 18)],
                _ => squad[random.Next(2, 10)]
            };
            var minute = random.Next(1, 91);
            var stoppage = 0;
            if (random.Next(20) == 0)
            {
                minute = random.Next(2) == 0 ? 45 : 90;
                stoppage = random.Next(1, minute == 45 ? 5 : 8);
            }

            match.Goals.Add(new Goal { Club = club, Player = scorer, Minute = minute, StoppageTime = stoppage });
            probability *= random.NextDouble();
        }
    }

    private static async Task SeedManagerAccountsAsync(
        UserManager<ApplicationUser> users, IConfiguration configuration, Club[] clubs)
    {
        for (var index = 0; index < League.Length; index++)
        {
            var details = League[index];
            var email = $"manager.{details.Key}@footballconnect.example";
            if (await users.FindByEmailAsync(email) is not null || await users.FindByNameAsync(email) is not null)
            {
                continue;
            }

            var manager = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = details.ManagerFirstName,
                LastName = details.ManagerLastName,
                ClubId = clubs[index].ClubId
            };

            var password = configuration[$"DemoSeed:ManagerPasswords:{details.Key}"];
            var created = string.IsNullOrEmpty(password)
                ? await users.CreateAsync(manager)
                : await users.CreateAsync(manager, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException($"Could not create demo manager {email}: " +
                    string.Join(", ", created.Errors.Select(error => error.Description)));
            }

            var assigned = await users.AddToRoleAsync(manager, RoleNames.Manager);
            if (!assigned.Succeeded)
            {
                throw new InvalidOperationException($"Could not assign the Manager role to {email}: " +
                    string.Join(", ", assigned.Errors.Select(error => error.Description)));
            }
        }
    }

    private static bool SameName(string name, string? other) =>
        string.Equals(name.Trim(), other, StringComparison.OrdinalIgnoreCase);
}
