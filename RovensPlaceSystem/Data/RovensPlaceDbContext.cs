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
    public DbSet<PriceChange> PriceChanges => Set<PriceChange>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ResortClosure> ResortClosures => Set<ResortClosure>();
    public DbSet<UnitMaintenance> UnitMaintenances => Set<UnitMaintenance>();
    public DbSet<ReservationUnitAssignment> ReservationUnitAssignments => Set<ReservationUnitAssignment>();
    public DbSet<AssistantKnowledgeEntry> AssistantKnowledgeEntries => Set<AssistantKnowledgeEntry>();
    public DbSet<ResortAccount> ResortAccounts => Set<ResortAccount>();
    public DbSet<GuestAccount> GuestAccounts => Set<GuestAccount>();
    public DbSet<GuestEmailChallenge> GuestEmailChallenges => Set<GuestEmailChallenge>();
    public DbSet<DailyIncomeEntry> DailyIncomeEntries => Set<DailyIncomeEntry>();
    public DbSet<GuestFeedback> GuestFeedbackEntries => Set<GuestFeedback>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GuestAccount>(entity =>
        {
            entity.Property(account => account.Id).ValueGeneratedNever();
            entity.Property(account => account.Email).HasMaxLength(254);
            entity.Property(account => account.NormalizedEmail).HasMaxLength(254);
            entity.Property(account => account.FullName).HasMaxLength(100);
            entity.HasIndex(account => account.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<GuestEmailChallenge>(entity =>
        {
            entity.HasKey(challenge => challenge.NormalizedEmail);
            entity.Property(challenge => challenge.NormalizedEmail).HasMaxLength(254);
            entity.Property(challenge => challenge.Email).HasMaxLength(254);
            entity.Property(challenge => challenge.FullName).HasMaxLength(100);
            entity.Property(challenge => challenge.ProtectedCode).HasMaxLength(512);
            entity.HasIndex(challenge => challenge.Id).IsUnique();
        });

        modelBuilder.Entity<GuestFeedback>(entity =>
        {
            entity.ToTable("GuestFeedback", table =>
                table.HasCheckConstraint("CK_GuestFeedback_Rating", "\"Rating\" BETWEEN 1 AND 5"));
            entity.Property(entry => entry.Topic).HasConversion<string>().HasMaxLength(16);
            entity.Property(entry => entry.Comment).HasMaxLength(500).IsRequired();
            entity.HasIndex(entry => new { entry.Topic, entry.Id });
        });

        modelBuilder.Entity<DailyIncomeEntry>(entity =>
        {
            entity.ToTable("DailyIncomeEntries");
            entity.HasKey(entry => entry.Date);
            entity.Property(entry => entry.Received).HasPrecision(11, 2);
            entity.Property(entry => entry.Refunded).HasPrecision(11, 2);
        });

        modelBuilder.Entity<ResortAccount>(entity =>
        {
            entity.ToTable("ResortAccounts");
            entity.Property(x => x.Username).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NormalizedUsername).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired().IsConcurrencyToken();
            entity.Property(x => x.RecoveryEmail).HasMaxLength(254);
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
                new AccommodationUnit { Id = 1, AccommodationTypeId = 1, UnitCode = "SFK-01", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 2, AccommodationTypeId = 1, UnitCode = "SFK-02", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 3, AccommodationTypeId = 1, UnitCode = "SFK-03", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 4, AccommodationTypeId = 1, UnitCode = "SFK-04", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 5, AccommodationTypeId = 1, UnitCode = "SFK-05", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 6, AccommodationTypeId = 2, UnitCode = "TFK-01 A", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 7, AccommodationTypeId = 2, UnitCode = "TFK-01 B", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 8, AccommodationTypeId = 3, UnitCode = "AC-01", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = true },
                new AccommodationUnit { Id = 9, AccommodationTypeId = 3, UnitCode = "AC-02", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = true },
                new AccommodationUnit { Id = 10, AccommodationTypeId = 2, UnitCode = "TFK-02 A", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 11, AccommodationTypeId = 2, UnitCode = "TFK-02 B", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 6, IsActive = true },
                new AccommodationUnit { Id = 12, AccommodationTypeId = 3, UnitCode = "AC-03", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = true },
                new AccommodationUnit { Id = 13, AccommodationTypeId = 3, UnitCode = "AC-04", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = true },
                // Retain non-rentable units for existing reservation history only.
                new AccommodationUnit { Id = 14, AccommodationTypeId = 3, UnitCode = "AC-05", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = false },
                new AccommodationUnit { Id = 15, AccommodationTypeId = 3, UnitCode = "AC-06", RoomCount = 1, MinimumGuests = 1, MaximumGuests = 10, IsActive = false });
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
                new PriceRule { Id = 4, AccommodationTypeId = 2, Amount = 3500m, RateBasis = "Flat", Period = null, IsActive = true },
                new PriceRule { Id = 5, AccommodationTypeId = 3, Amount = 5000m, RateBasis = "Flat", Period = "PerDay", IsActive = true },
                new PriceRule { Id = 6, AccommodationTypeId = 5, Amount = 500m, RateBasis = "Flat", Period = "PerDay", IsActive = true },
                new PriceRule { Id = 7, AccommodationTypeId = 6, Amount = 100m, RateBasis = "PerGuest", IsActive = true });
        });

        modelBuilder.Entity<PriceChange>(entity =>
        {
            entity.ToTable("PriceChanges");
            entity.Property(change => change.PreviousAmount).HasPrecision(10, 2);
            entity.Property(change => change.NewAmount).HasPrecision(10, 2);
            entity.Property(change => change.ChangedBy).HasMaxLength(100).IsRequired();
            entity.HasOne(change => change.PriceRule).WithMany().HasForeignKey(change => change.PriceRuleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(change => change.ChangedAtUtc);
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasIndex(reservation => new { reservation.GuestAccountId, reservation.CreatedAtUtc });
            entity.HasIndex(reservation => reservation.ApprovalEmailStatus);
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

        modelBuilder.Entity<ReservationRoomMove>(entity =>
        {
            entity.ToTable("ReservationRoomMoves");
            entity.Property(move => move.PreviousRoom).HasMaxLength(30).IsRequired();
            entity.Property(move => move.ReplacementRoom).HasMaxLength(30).IsRequired();
            entity.Property(move => move.Reason).HasMaxLength(300).IsRequired();
            entity.Property(move => move.ChangedBy).HasMaxLength(100).IsRequired();
            entity.Property(move => move.AdditionalCharge).HasPrecision(10, 2);
            entity.HasOne(move => move.Reservation).WithMany(reservation => reservation.RoomMoves)
                .HasForeignKey(move => move.ReservationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ResortClosure>(entity =>
        {
            entity.ToTable("ResortClosures");
            entity.Property(x => x.PublicNotice).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.StartDate, x.EndDate });
        });

        modelBuilder.Entity<UnitMaintenance>(entity =>
        {
            entity.ToTable("UnitMaintenances");
            entity.Property(x => x.Notice).HasMaxLength(300).IsRequired();
            entity.HasIndex(x => new { x.AccommodationUnitId, x.StartDate, x.EndDate, x.IsActive });
            entity.HasOne(x => x.AccommodationUnit).WithMany()
                .HasForeignKey(x => x.AccommodationUnitId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReservationUnitAssignment>(entity =>
        {
            entity.ToTable("ReservationUnitAssignments");
            entity.HasKey(x => new { x.ReservationId, x.AccommodationUnitId });
            entity.HasOne(x => x.Reservation).WithMany(x => x.UnitAssignments)
                .HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.AccommodationUnit).WithMany()
                .HasForeignKey(x => x.AccommodationUnitId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.AccommodationUnitId);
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
                    Question = "What local sights can guests visit in Burgos?",
                    Answer = "Local sights around Burgos include Cabongaoan White Sand Beach, Pao Beach, Paratek Beach, Rolling Hills, and Sangbay Falls. Cabongaoan Beach is known for its pale sand and clear water. The Death/Depth Pool is among the coastal rock formations; reaching it involves a walk over sharp, uneven rocks, so wear sturdy footwear. Pao Beach is another coastal option, and visitors may encounter rock formations around Paratek Beach. Ask resort staff to confirm current access, directions, fees, and conditions for all sights before setting out. Tides and waves can make the Death/Depth Pool dangerous; ask staff about current conditions and do not enter if conditions are rough or uncertain.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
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
                    Answer = "Guests can buy fresh ingredients and supplies at Burgos Public Market before traveling to the beach. Nearby sari-sari stores and the resort's small shop may have basic items. The resort shop has limited essentials such as drinking water, ice, charcoal, beer, and basic condiments; availability can vary. Ask resort staff what is available today. Guests should bring the food and ingredients they plan to cook.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -13,
                    Question = "Does the resort prepare or sell food, and where can guests get food?",
                    Answer = "Guests should buy and bring their own raw or cooked food and ingredients before arriving. Burgos Public Market is a place to buy fresh produce, meat, seafood, and dry goods on the way to the beach. The resort has a small shop with limited essentials such as drinking water, ice, charcoal, beer, and basic condiments; availability may vary. Guests can use the shared cooking facilities and barbecue grills to prepare meals. Informal paluto help from nearby residents or caretakers may sometimes be available, but it is not an official or guaranteed resort service. Please confirm current options with staff.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -14,
                    Question = "Which cooking and bathroom facilities are available, and are they private or shared?",
                    Answer = "The resort provides a shared kitchen for guests, especially those staying in Single Fan and Twin Fan Kubos. It has a charcoal stove and barbecue grills; charcoal is sold separately. Please confirm kitchen access for a specific tent or room booking with staff. Guests in Single Fan and Twin Fan Kubos and tent campers share the restroom block, which has seven toilets, and the outdoor beach showers. The Air-Conditioned Room includes a private kitchen with a refrigerator, rice cooker, electric kettle, and cooking and dining wares. The Air-Conditioned Room and Kubo Deluxe each have a private bathroom.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -15,
                    Question = "What is the current rate for tent or camping stays?",
                    Answer = "The standard resort entrance fee is ₱100 per guest, and pitching your own tent is included after paying the entrance fee. Please contact resort staff to confirm the current rate and arrangements before your visit.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -16,
                    Question = "What should guests know about directions, access, fees, and hours for nearby sights?",
                    Answer = "Guests can travel to Burgos Public Market and arrange a tricycle to Roven's Place. Please contact resort staff before traveling to confirm the current bus route, tricycle fare and availability, road conditions, and return ride. The standard resort entrance fee is ₱100 per guest, with tent pitching included. Resort hours shared with the project are 8:00 AM–4:00 PM for day use and 4:00 PM–10:00 PM for night use; confirm the current schedule and rules with staff. Quiet hours begin at 10:00 PM. Fees and visiting hours for nearby sights may differ, so confirm them with staff before your trip. The walk to the Death/Depth Pool crosses sharp, uneven rocks; wear sturdy footwear and ask staff about that day's tide and conditions. No fixed time guarantees safe swimming, and night swimming at the pool should not be assumed safe or allowed.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -17,
                    Question = "How can I travel from Alaminos to Roven's Place by public transportation?",
                    Answer = "From the Alaminos City Bus Terminal, ask for a bus bound for Santa Cruz, Zambales, and confirm with the driver or conductor that it passes Burgos Public Market. If available, a local jeepney may also travel that route. Ask to be dropped off at Burgos Public Market, then hire a tricycle to Cabongaoan Beach and Roven's Place. The tricycle ride is about an hour and is often reported at around ₱350 per tricycle for up to three or four passengers. Bus availability, fares, and tricycle prices can change, so confirm them before traveling. Arrange a return pickup with your tricycle driver, since rides may be limited near the beach.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                },
                new AssistantKnowledgeEntry
                {
                    Id = -18,
                    Question = "Is swimming at the Death/Depth Pool allowed or safe? What should guests know?",
                    Answer = "The Death/Depth Pool is a deep natural pool beside sharp, uneven rocks. Swimming may be possible when conditions are calm, but it is not always safe. Tide and waves change, so no fixed time guarantees safe swimming. Ask resort staff about current conditions before going in, follow local warnings, and wear aqua shoes. If the water is rough or safety is uncertain, stay out and enjoy the view from shore.",
                    UpdatedAtUtc = new DateTime(2026, 10, 22, 0, 0, 0, DateTimeKind.Utc)
                });
        });
    }
}

public sealed class RovensPlacePostgresMigrationsDbContext(DbContextOptions<RovensPlacePostgresMigrationsDbContext> options)
    : RovensPlaceDbContext(options);
