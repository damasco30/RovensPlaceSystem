using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Data;

public class RovensPlaceDbContext : DbContext
{
    public RovensPlaceDbContext(DbContextOptions<RovensPlaceDbContext> options) : base(options) { }

    protected RovensPlaceDbContext(DbContextOptions options) : base(options) { }

    public DbSet<AccommodationType> AccommodationTypes => Set<AccommodationType>();
    public DbSet<AccommodationUnit> AccommodationUnits => Set<AccommodationUnit>();
    public DbSet<PriceRule> PriceRules => Set<PriceRule>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ResortClosure> ResortClosures => Set<ResortClosure>();
    public DbSet<AssistantKnowledgeEntry> AssistantKnowledgeEntries => Set<AssistantKnowledgeEntry>();
    public DbSet<ResortAccount> ResortAccounts => Set<ResortAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ResortAccount>(entity =>
        {
            entity.ToTable("ResortAccounts");
            entity.Property(x => x.Username).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NormalizedUsername).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.NormalizedUsername).IsUnique();
            entity.HasIndex(x => x.Role);
        });

        modelBuilder.Entity<AccommodationType>(entity =>
        {
            entity.ToTable("AccommodationTypes");
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.HasData(
                new AccommodationType { Id = 1, Name = "Single Fan Kubo", Description = "Fan-cooled single-room kubo.", IsActive = true },
                new AccommodationType { Id = 2, Name = "Twin Fan Kubo", Description = "Two-room fan-cooled kubo.", IsActive = true },
                new AccommodationType { Id = 3, Name = "Air-Conditioned Room", Description = "Air-conditioned guest room.", IsActive = true },
                new AccommodationType { Id = 5, Name = "Open Cottage - Day Use", Description = "Open cottage for day use.", IsActive = true },
                new AccommodationType { Id = 6, Name = "Tent Camping", Description = "Tent camping area; exact assigned spaces need confirmation.", IsActive = true });
        });

        modelBuilder.Entity<AccommodationUnit>(entity =>
        {
            entity.ToTable("AccommodationUnits");
            entity.Property(x => x.UnitCode).HasMaxLength(30).IsRequired();
            entity.HasIndex(x => x.UnitCode).IsUnique();
            entity.HasOne(x => x.AccommodationType).WithMany(x => x.Units)
                .HasForeignKey(x => x.AccommodationTypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasData(
                new AccommodationUnit { Id = 1, AccommodationTypeId = 1, UnitCode = "SK-01", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 2, AccommodationTypeId = 1, UnitCode = "SK-02", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 3, AccommodationTypeId = 1, UnitCode = "SK-03", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 4, AccommodationTypeId = 1, UnitCode = "SK-04", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 5, AccommodationTypeId = 1, UnitCode = "SK-05", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 6, AccommodationTypeId = 2, UnitCode = "TK1A-1B", RoomCount = 2, MinimumGuests = 8, MaximumGuests = 12, IsActive = true },
                new AccommodationUnit { Id = 7, AccommodationTypeId = 2, UnitCode = "TK2A-2B", RoomCount = 2, MinimumGuests = 8, MaximumGuests = 12, IsActive = true },
                new AccommodationUnit { Id = 8, AccommodationTypeId = 3, UnitCode = "AC-01", RoomCount = 1, IsActive = true },
                new AccommodationUnit { Id = 9, AccommodationTypeId = 3, UnitCode = "AC-02", RoomCount = 1, IsActive = true });
        });

        modelBuilder.Entity<PriceRule>(entity =>
        {
            entity.ToTable("PriceRules");
            entity.Property(x => x.Amount).HasPrecision(10, 2);
            entity.Property(x => x.RateBasis).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Period).HasMaxLength(30);
            entity.HasOne(x => x.AccommodationType).WithMany(x => x.PriceRules)
                .HasForeignKey(x => x.AccommodationTypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasData(
                new PriceRule { Id = 1, AccommodationTypeId = 1, MinimumGuests = 2, MaximumGuests = 3, Amount = 1500m, RateBasis = "GuestTier", Period = "PerDay", IsActive = true },
                new PriceRule { Id = 2, AccommodationTypeId = 1, MinimumGuests = 4, MaximumGuests = 4, Amount = 2000m, RateBasis = "GuestTier", Period = "PerDay", IsActive = true },
                new PriceRule { Id = 3, AccommodationTypeId = 1, MinimumGuests = 5, MaximumGuests = 6, Amount = 2500m, RateBasis = "GuestTier", Period = "PerDay", IsActive = true },
                new PriceRule { Id = 4, AccommodationTypeId = 2, Amount = 3500m, RateBasis = "Flat", Period = null, IsActive = true });
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.ToTable("Reservations");
            entity.Property(x => x.GuestName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ContactNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.AlternateContact).HasMaxLength(100);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.SpecialRequests).HasMaxLength(1000);
            entity.HasIndex(x => new { x.CheckInDate, x.CheckOutDate, x.Status });
            entity.HasOne(x => x.AccommodationType).WithMany().HasForeignKey(x => x.AccommodationTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.AccommodationUnit).WithMany().HasForeignKey(x => x.AccommodationUnitId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ResortClosure>(entity =>
        {
            entity.ToTable("ResortClosures");
            entity.Property(x => x.PublicNotice).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.StartDate, x.EndDate });
        });

        modelBuilder.Entity<AssistantKnowledgeEntry>(entity =>
        {
            entity.ToTable("AssistantKnowledgeEntries");
            entity.Property(x => x.Question).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Answer).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => x.UpdatedAtUtc);
            entity.HasData(
                new AssistantKnowledgeEntry
                {
                    Id = -10,
                    Question = "What local sightseeing spots can I visit in Burgos, Pangasinan?",
                    Answer = "The official Province of Pangasinan lists Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls among Burgos' natural attractions. These are sightseeing suggestions, not resort recommendations. Please ask resort staff to confirm current access, directions, fees, and conditions before visiting.",
                    UpdatedAtUtc = new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -11,
                    Question = "What is the Death Pool at Cabongaoan Beach?",
                    Answer = "Cabongaoan Beach in Burgos is known for a natural coastal rock pool popularly called the Death Pool, sometimes called the Depth Pool. Waves and tides can make the area dangerous, so do not assume it is safe for swimming. Ask local staff about current conditions and follow posted warnings.",
                    UpdatedAtUtc = new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -12,
                    Question = "Where can I buy food, snacks, or basic amenities near the resort?",
                    Answer = "There are nearby local sari-sari stores where guests can buy snacks and basic everyday items. Please ask resort staff for the nearest store and what is available today. We do not have confirmed information about whether the resort prepares meals, so please check with staff before relying on the resort for food.",
                    UpdatedAtUtc = new DateTime(2026, 10, 17, 0, 0, 0, DateTimeKind.Utc)
                });
        });
    }
}

public sealed class RovensPlacePostgresMigrationsDbContext(DbContextOptions<RovensPlacePostgresMigrationsDbContext> options)
    : RovensPlaceDbContext(options);
