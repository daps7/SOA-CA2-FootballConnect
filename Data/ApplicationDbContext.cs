using FootballConnect.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FootballConnect.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Club> Clubs { get; set; }

    public DbSet<Player> Players { get; set; }

    public DbSet<Match> Matches { get; set; }

    public DbSet<Goal> Goals { get; set; }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>()
            .HasOne(p => p.Club)
            .WithMany(c => c.Players)
            .HasForeignKey(p => p.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Match>()
            .HasOne(m => m.HomeClub)
            .WithMany()
            .HasForeignKey(m => m.HomeClubId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Match>()
            .HasOne(m => m.AwayClub)
            .WithMany()
            .HasForeignKey(m => m.AwayClubId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Goal>()
            .HasOne(g => g.Match)
            .WithMany(m => m.Goals)
            .HasForeignKey(g => g.MatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Goal>()
            .HasOne(g => g.Player)
            .WithMany(p => p.Goals)
            .HasForeignKey(g => g.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Goal>()
            .HasOne(g => g.Club)
            .WithMany()
            .HasForeignKey(g => g.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(user => user.Club)
            .WithMany()
            .HasForeignKey(user => user.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(user => user.Player)
            .WithMany()
            .HasForeignKey(user => user.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasIndex(user => user.PlayerId)
            .IsUnique();
    }
}
