using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;
using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace RovensPlaceSystem.Services
{
    public class ReservationService : IGuestAvailabilityLookup
    {
        public sealed record RoomAssignmentOption(int Id, string UnitCode, int? MaximumGuests, bool HeldForRequest, string? UnavailableReason);
        public sealed record RoomReplacementOption(AccommodationUnit Room, string? UnavailableReason);
        public sealed record RoomReassignmentOptions(List<AccommodationUnit> AssignedRooms, List<RoomReplacementOption> Replacements);
        public sealed record RoomMoveDetails(string Reason, bool GuestRequested, decimal? AdditionalCharge, bool GuestAgreedToCharge);

        internal const int GuestNameLimit = 100;
        internal const int BackupContactLimit = 80;
        private static readonly int[] RoomTypeIds = [1, 2, 3];

        private readonly RovensPlaceDbContext _database;

        public ReservationService(RovensPlaceDbContext database)
        {
            _database = database;
        }

        public static DateTime ManilaNow => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila"));

        public static bool IsCheckoutOverdue(DateOnly checkout) =>
            ManilaNow >= checkout.ToDateTime(new TimeOnly(12, 0));

        public async Task<List<AccommodationUnit>> GetBookableUnitsAsync(CancellationToken cancellationToken = default)
        {
            return await _database.AccommodationUnits.AsNoTracking()
                .Include(unit => unit.AccommodationType)
                .Where(unit => unit.IsActive && (unit.AccommodationTypeId == 1 || unit.AccommodationTypeId == 2 || unit.AccommodationTypeId == 3))
                .OrderBy(unit => unit.AccommodationTypeId)
                .ThenBy(unit => unit.UnitCode)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<UnitMaintenance>> GetActiveMaintenanceAsync(CancellationToken cancellationToken = default)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return await _database.UnitMaintenances.AsNoTracking()
                .Include(item => item.AccommodationUnit)
                .Where(item => item.IsActive && item.EndDate >= today)
                .OrderBy(item => item.StartDate)
                .ThenBy(item => item.AccommodationUnit.UnitCode)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<AccommodationUnit>> GetAvailableUnitsAsync(
            int accommodationTypeId,
            DateOnly checkIn,
            DateOnly checkOut,
            int? excludedReservationId = null,
            CancellationToken cancellationToken = default)
        {
            var (units, blocked) = await GetUnitAvailabilityAsync(accommodationTypeId, checkIn, checkOut,
                excludedReservationId, forAssignment: false, cancellationToken);
            return units.Where(unit => !blocked.ContainsKey(unit.Id)).ToList();
        }

        private async Task<(List<AccommodationUnit> Units, Dictionary<int, string> Blocked)> GetUnitAvailabilityAsync(
            int accommodationTypeId, DateOnly checkIn, DateOnly checkOut, int? excludedReservationId,
            bool forAssignment, CancellationToken cancellationToken = default)
        {
            if (checkOut <= checkIn || accommodationTypeId is not (1 or 2 or 3))
                return ([], []);

            var units = await _database.AccommodationUnits.AsNoTracking()
                .Where(unit => unit.AccommodationTypeId == accommodationTypeId && unit.IsActive)
                .OrderBy(unit => unit.UnitCode)
                .ToListAsync(cancellationToken);
            if (units.Count == 0)
                return (units, []);

            var unitIds = units.Select(unit => unit.Id).ToArray();
            var today = DateOnly.FromDateTime(ManilaNow);
            var blockCurrentOccupants = forAssignment && checkIn <= today;
            var checkedInGuests = await _database.Reservations.AsNoTracking()
                .Include(item => item.UnitAssignments)
                .Where(item => item.CheckedInAtUtc != null && item.CheckedOutAtUtc == null &&
                    (item.AccommodationUnitId.HasValue && unitIds.Contains(item.AccommodationUnitId.Value) ||
                        item.UnitAssignments.Any(assignment => unitIds.Contains(assignment.AccommodationUnitId))) &&
                    (blockCurrentOccupants || item.CheckOutDate <= today) &&
                    (!excludedReservationId.HasValue || item.Id != excludedReservationId.Value))
                .ToListAsync(cancellationToken);

            var activeReservations = await _database.Reservations.AsNoTracking()
                .Where(reservation => (reservation.Status == "Pending" || reservation.Status == "Approved") &&
                    reservation.CheckInDate < checkOut && reservation.CheckOutDate > checkIn &&
                    (reservation.AccommodationUnitId.HasValue && unitIds.Contains(reservation.AccommodationUnitId.Value) ||
                        reservation.UnitAssignments.Any(assignment => unitIds.Contains(assignment.AccommodationUnitId)) ||
                        reservation.AccommodationTypeId == accommodationTypeId &&
                        reservation.AccommodationUnitId == null && !reservation.UnitAssignments.Any()) &&
                    (!excludedReservationId.HasValue || reservation.Id != excludedReservationId.Value))
                .Include(reservation => reservation.UnitAssignments)
                .ToListAsync(cancellationToken);
            var maintenance = await _database.UnitMaintenances.AsNoTracking()
                .Where(item => item.IsActive && item.AccommodationUnit.AccommodationTypeId == accommodationTypeId &&
                    item.StartDate < checkOut && item.EndDate > checkIn)
                .ToListAsync(cancellationToken);

            var blocked = new Dictionary<int, string>();
            foreach (var guest in checkedInGuests.Where(item => blockCurrentOccupants || IsCheckoutOverdue(item.CheckOutDate)))
                foreach (var id in AssignedUnitIds(guest))
                    blocked.TryAdd(id, "Occupied by a checked-in guest");
            foreach (var item in maintenance)
                blocked.TryAdd(item.AccommodationUnitId, "Under maintenance during these dates");
            foreach (var unit in units.Where(unit => unit.NeedsCleaning))
                blocked.TryAdd(unit.Id, "Cleaning needed");
            foreach (var reservation in activeReservations)
            {
                var reason = reservation.Status == "Pending" ? "Held for another request" : "Booked for these dates";
                foreach (var id in AssignedUnitIds(reservation))
                    blocked.TryAdd(id, reason);
            }

            // Older requests were saved before room assignment existed. Reserve the lowest-numbered
            // available units for those requests conservatively until they are finalized.
            foreach (var legacyRequest in activeReservations
                .Where(reservation => !reservation.AccommodationUnitId.HasValue && reservation.UnitAssignments.Count == 0)
                .OrderBy(reservation => reservation.CheckInDate)
                .ThenBy(reservation => reservation.Id))
            {
                var candidates = units.Where(unit => !blocked.ContainsKey(unit.Id) &&
                    !maintenance.Any(item => item.AccommodationUnitId == unit.Id &&
                        item.StartDate < legacyRequest.CheckOutDate && item.EndDate > legacyRequest.CheckInDate)).ToList();
                var coveredGuests = 0;
                foreach (var unit in candidates)
                {
                    blocked.TryAdd(unit.Id, "Held for an older overlapping request");
                    coveredGuests += unit.MaximumGuests ?? legacyRequest.GuestCount;
                    if (coveredGuests >= legacyRequest.GuestCount)
                        break;
                }
                if (coveredGuests < legacyRequest.GuestCount)
                    foreach (var unit in candidates)
                        blocked.TryAdd(unit.Id, "Held for an older overlapping request");
            }

            return (units, blocked);
        }

        public async Task<IReadOnlyList<GuestAvailabilityCount>> GetAvailabilityAsync(
            DateOnly checkIn,
            DateOnly checkOut,
            CancellationToken cancellationToken = default)
        {
            if (checkOut <= checkIn)
                return [];

            var units = await GetBookableUnitsAsync(cancellationToken);
            var results = new List<GuestAvailabilityCount>();
            foreach (var typeGroup in units.GroupBy(unit => new { unit.AccommodationTypeId, unit.AccommodationType.Name }))
            {
                var available = await GetAvailableUnitsAsync(
                    typeGroup.Key.AccommodationTypeId,
                    checkIn,
                    checkOut,
                    cancellationToken: cancellationToken);
                results.Add(new GuestAvailabilityCount(typeGroup.Key.Name, available.Count, typeGroup.Count()));
            }

            return results;
        }

        public async Task<GuestRoomReadiness> GetRoomReadinessAsync(CancellationToken cancellationToken = default)
        {
            var units = await GetBookableUnitsAsync(cancellationToken);
            var guests = await _database.Reservations.AsNoTracking().Include(item => item.UnitAssignments)
                .Where(item => item.CheckedInAtUtc != null && item.CheckedOutAtUtc == null)
                .ToListAsync(cancellationToken);
            var occupied = guests.SelectMany(AssignedUnitIds).ToHashSet();
            var today = DateOnly.FromDateTime(ManilaNow);
            var availability = await GetAvailabilityAsync(today, today.AddDays(1), cancellationToken);
            return new GuestRoomReadiness(units.Count, units.Count(unit => occupied.Contains(unit.Id)),
                units.Count(unit => unit.NeedsCleaning), availability.Sum(item => item.AvailableUnits));
        }

        public async Task<(List<string> UnitCodes, string? Error)> AddGuestReservationAsync(
            ClaimsPrincipal guest,
            Reservation reservation,
            int unitsNeeded,
            CancellationToken cancellationToken = default)
        {
            var guestId = GuestEmailAccessService.GetGuestId(guest);
            if (guestId is null)
                throw new UnauthorizedAccessException("Sign in with a verified email to send a request.");

            if (reservation.GuestName.Trim().Length is < 1 or > GuestNameLimit ||
                reservation.GuestCount < 1 || reservation.CheckInDate < DateOnly.FromDateTime(ManilaNow) ||
                reservation.CheckOutDate <= reservation.CheckInDate)
                return ([], "Check your name, stay dates, and guest count.");

            if (reservation.ContactNumber.Trim().Length > 40 ||
                reservation.AlternateContact?.Trim().Length > BackupContactLimit)
                return ([], "Enter a shorter phone number or Messenger contact.");

            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (!await _database.GuestAccounts.AnyAsync(account => account.Id == guestId, cancellationToken))
                throw new UnauthorizedAccessException("Sign in with a verified email to send a request.");

            if (!await _database.AccommodationTypes.AnyAsync(type => type.Id == reservation.AccommodationTypeId &&
                type.IsActive, cancellationToken))
                return ([], "Choose an available accommodation.");

            var requests = _database.Reservations.Where(item => item.GuestAccountId == guestId);
            if (await requests.AnyAsync(item => !item.IsArchived && (item.Status == "Pending" || item.Status == "Approved") &&
                item.AccommodationTypeId == reservation.AccommodationTypeId && item.CheckInDate == reservation.CheckInDate &&
                item.CheckOutDate == reservation.CheckOutDate, cancellationToken))
                return ([], "You already have a request for this accommodation and these dates.");

            var now = DateTime.UtcNow;
            if (await requests.CountAsync(item => item.CreatedAtUtc >= now.AddHours(-24), cancellationToken) >= 3)
                return ([], "This account has reached today’s request limit. Please try again later or contact the resort.");

            List<AccommodationUnit> assignedUnits = [];
            if (RoomTypeIds.Contains(reservation.AccommodationTypeId))
            {
                if (unitsNeeded is < 1 or > 2)
                    return ([], "Choose an accommodation and room count before sending your request.");

                var availableUnits = await GetAvailableUnitsAsync(reservation.AccommodationTypeId,
                    reservation.CheckInDate, reservation.CheckOutDate, cancellationToken: cancellationToken);
                assignedUnits = availableUnits.Take(unitsNeeded).ToList();
                if (assignedUnits.Count != unitsNeeded ||
                    assignedUnits.Sum(unit => unit.MaximumGuests ?? 0) < reservation.GuestCount)
                    return ([], "The room availability changed. Please choose another room or contact the resort.");

                reservation.AccommodationUnitId = assignedUnits[0].Id;
                foreach (var unit in assignedUnits)
                    reservation.UnitAssignments.Add(new ReservationUnitAssignment { AccommodationUnitId = unit.Id });
            }

            reservation.GuestAccountId = guestId;
            reservation.CreatedAtUtc = now;
            reservation.Status = "Pending";
            _database.Reservations.Add(reservation);
            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (assignedUnits.Select(unit => unit.UnitCode).ToList(), null);
        }

        public async Task<List<AccommodationUnit>> GetRoomInventoryAsync(CancellationToken cancellationToken = default) =>
            await GetBookableUnitsAsync(cancellationToken);

        public async Task<string?> AddMaintenanceAsync(UnitMaintenance maintenance, CancellationToken cancellationToken = default)
        {
            if (maintenance.EndDate <= maintenance.StartDate)
                return "Choose an end date after the start date.";

            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var unit = await _database.AccommodationUnits.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == maintenance.AccommodationUnitId && item.IsActive &&
                    (item.AccommodationTypeId == 1 || item.AccommodationTypeId == 2 || item.AccommodationTypeId == 3), cancellationToken);
            if (unit is null)
                return "Choose an active guest room.";

            var overlapsAssignedReservation = await _database.Reservations.AnyAsync(reservation =>
                (reservation.Status == "Pending" || reservation.Status == "Approved") &&
                reservation.CheckInDate < maintenance.EndDate && reservation.CheckOutDate > maintenance.StartDate &&
                (reservation.AccommodationUnitId == unit.Id ||
                    reservation.UnitAssignments.Any(assignment => assignment.AccommodationUnitId == unit.Id)), cancellationToken);
            if (overlapsAssignedReservation)
                return "This room has a pending or approved request during those dates. Resolve or adjust that request before scheduling maintenance.";

            var overlapsUnassignedReservation = await _database.Reservations.AnyAsync(reservation =>
                reservation.AccommodationTypeId == unit.AccommodationTypeId &&
                (reservation.Status == "Pending" || reservation.Status == "Approved") &&
                reservation.AccommodationUnitId == null && !reservation.UnitAssignments.Any() &&
                reservation.CheckInDate < maintenance.EndDate && reservation.CheckOutDate > maintenance.StartDate, cancellationToken);
            if (overlapsUnassignedReservation)
                return "There is an older request without a room assignment during those dates. Review it before scheduling maintenance.";

            maintenance.Notice = (maintenance.Notice ?? "").Trim();
            if (maintenance.Notice.Length > 300)
                return "Keep the maintenance note to 300 characters or fewer.";

            _database.UnitMaintenances.Add(maintenance);
            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        public async Task<bool> SetMaintenanceActiveAsync(int maintenanceId, bool isActive, CancellationToken cancellationToken = default)
        {
            var maintenance = await _database.UnitMaintenances.FindAsync([maintenanceId], cancellationToken);
            if (maintenance is null)
                return false;
            maintenance.IsActive = isActive;
            await _database.SaveChangesAsync(cancellationToken);
            return true;
        }
        public async Task<List<Reservation>> GetDeskReservationsAsync()
        {
            return await _database.Reservations.AsNoTracking()
                .AsSplitQuery()
                .Include(reservation => reservation.AccommodationType)
                .Include(reservation => reservation.AccommodationUnit)
                .Include(reservation => reservation.UnitAssignments)
                    .ThenInclude(assignment => assignment.AccommodationUnit)
                .Include(reservation => reservation.RoomMoves)
                .OrderByDescending(reservation => reservation.CreatedAtUtc)
                .ToListAsync();
        }
        public async Task<List<RoomAssignmentOption>> GetRoomAssignmentOptionsAsync(int reservationId)
        {
            var reservation = await _database.Reservations.AsNoTracking().Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);
            if (reservation is null || reservation.IsArchived || reservation.CheckedInAtUtc.HasValue || reservation.CheckedOutAtUtc.HasValue)
                return [];

            var heldIds = AssignedUnitIds(reservation);
            var (units, blocked) = await GetApprovalRoomAvailabilityAsync(reservation, heldIds, forAssignment: true);
            return units.Select(unit => new RoomAssignmentOption(unit.Id, unit.UnitCode, unit.MaximumGuests,
                heldIds.Contains(unit.Id), blocked.GetValueOrDefault(unit.Id))).ToList();
        }

        public async Task<RoomReassignmentOptions?> GetRoomReassignmentOptionsAsync(int reservationId, ClaimsPrincipal user)
        {
            await AccountService.RequireActiveDeskAccountAsync(_database, user);
            var reservation = await _database.Reservations.AsNoTracking().Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);
            if (reservation is null || ReassignmentDates(reservation) is not { } dates)
                return null;

            var assignedIds = AssignedUnitIds(reservation);
            if (assignedIds.Count == 0) return null;
            var assignedRooms = await _database.AccommodationUnits.AsNoTracking()
                .Where(unit => assignedIds.Contains(unit.Id)).OrderBy(unit => unit.UnitCode).ToListAsync();
            var replacements = new List<RoomReplacementOption>();
            foreach (var typeId in RoomTypeIds)
            {
                var (units, blocked) = await GetUnitAvailabilityAsync(typeId, dates.Start, dates.End, reservation.Id, forAssignment: true);
                replacements.AddRange(units.Where(unit => !assignedIds.Contains(unit.Id))
                    .Select(unit => new RoomReplacementOption(unit, blocked.GetValueOrDefault(unit.Id))));
            }
            return new RoomReassignmentOptions(assignedRooms, replacements);
        }

        public async Task<string?> ReassignRoomAsync(int reservationId, int oldRoomId, int newRoomId,
            IReadOnlyCollection<int> expectedRoomIds, bool holdOldRoom, RoomMoveDetails move, ClaimsPrincipal user)
        {
            _database.ChangeTracker.Clear();
            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var changedBy = await AccountService.RequireActiveDeskAccountAsync(_database, user);
            var reservation = await _database.Reservations.Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);
            if (reservation is null || ReassignmentDates(reservation) is not { } dates)
                return "Only an active, approved stay can be reassigned.";

            var assignedIds = AssignedUnitIds(reservation);
            if (!assignedIds.Contains(oldRoomId) || assignedIds.Contains(newRoomId) || !assignedIds.SetEquals(expectedRoomIds))
                return "The room assignment changed. Reopen the request to see the latest assigned rooms.";

            var replacement = await _database.AccommodationUnits.AsNoTracking().SingleOrDefaultAsync(unit => unit.Id == newRoomId);
            if (replacement is null || !replacement.IsActive || !RoomTypeIds.Contains(replacement.AccommodationTypeId))
                return "Choose an active guest room.";
            var (units, blocked) = await GetUnitAvailabilityAsync(replacement.AccommodationTypeId,
                dates.Start, dates.End, reservation.Id, forAssignment: true);
            var newRoom = units.SingleOrDefault(unit => unit.Id == newRoomId);
            if (newRoom is null) return "Choose an active guest room.";
            if (blocked.TryGetValue(newRoomId, out var reason)) return $"The replacement room is unavailable. {reason}.";

            var previousRooms = await _database.AccommodationUnits.Where(unit => assignedIds.Contains(unit.Id)).ToListAsync();
            var retainedCapacity = previousRooms.Where(unit => unit.Id != oldRoomId).Sum(unit => unit.MaximumGuests ?? reservation.GuestCount);
            if (retainedCapacity + (newRoom.MaximumGuests ?? reservation.GuestCount) < reservation.GuestCount)
                return "The new room assignment does not have enough capacity for this group.";

            var oldRoom = previousRooms.Single(unit => unit.Id == oldRoomId);
            var typeChanged = oldRoom.AccommodationTypeId != newRoom.AccommodationTypeId;
            var moveReason = move.Reason.Trim();
            if (moveReason.Length > 300 || typeChanged && moveReason.Length == 0)
                return "Enter a reason for the room-type change, up to 300 characters.";

            var charge = move.AdditionalCharge ?? 0m;
            if (charge < 0m || charge > AccommodationPricingService.MaximumAmount || decimal.Round(charge, 2) != charge)
                return "Enter a valid additional charge with up to two decimal places.";
            if (charge > 0m)
            {
                if (!typeChanged || !move.GuestRequested || !move.GuestAgreedToCharge)
                    return "An extra charge requires a guest-requested room-type change and the guest’s agreement.";
                await AccountService.RequireActiveOwnerAsync(_database, user);
            }

            if (holdOldRoom || reservation.CheckedInAtUtc.HasValue) oldRoom.NeedsCleaning = true;
            assignedIds.Remove(oldRoomId);
            assignedIds.Add(newRoomId);
            var primaryRoomId = reservation.AccommodationUnitId is int primary && assignedIds.Contains(primary) ? primary : newRoomId;
            SetAssignedRooms(reservation, assignedIds, primaryRoomId);
            reservation.RoomMoves.Add(new ReservationRoomMove
            {
                ReservationId = reservation.Id,
                PreviousRoom = oldRoom.UnitCode,
                ReplacementRoom = newRoom.UnitCode,
                Reason = moveReason,
                ChangedBy = changedBy,
                ChangedAtUtc = DateTime.UtcNow,
                GuestRequested = typeChanged && move.GuestRequested,
                AdditionalCharge = charge
            });
            await _database.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }

        private async Task<(List<AccommodationUnit> Units, Dictionary<int, string> Blocked)> GetApprovalRoomAvailabilityAsync(
            Reservation reservation, HashSet<int> heldIds, bool forAssignment, DateOnly? fromDate = null)
        {
            var start = fromDate ?? reservation.CheckInDate;
            var (units, blocked) = await GetUnitAvailabilityAsync(reservation.AccommodationTypeId,
                start, reservation.CheckOutDate, reservation.Id, forAssignment);
            if (heldIds.Count == 0) return (units, blocked);

            var otherTypeIds = await _database.AccommodationUnits.AsNoTracking()
                .Where(room => heldIds.Contains(room.Id) && room.AccommodationTypeId != reservation.AccommodationTypeId)
                .Select(room => room.AccommodationTypeId).Distinct().ToListAsync();
            foreach (var typeId in otherTypeIds)
            {
                var (otherRooms, otherBlocks) = await GetUnitAvailabilityAsync(typeId,
                    start, reservation.CheckOutDate, reservation.Id, forAssignment);
                units.AddRange(otherRooms.Where(room => heldIds.Contains(room.Id)));
                foreach (var roomId in heldIds)
                    if (otherBlocks.TryGetValue(roomId, out var reason))
                        blocked.TryAdd(roomId, reason);
            }
            return (units, blocked);
        }

        private static (DateOnly Start, DateOnly End)? ReassignmentDates(Reservation reservation)
        {
            var today = DateOnly.FromDateTime(ManilaNow);
            if (reservation.IsArchived || reservation.Status != "Approved" || reservation.CheckedOutAtUtc.HasValue ||
                reservation.AccommodationTypeId is not (1 or 2 or 3) ||
                (!reservation.CheckedInAtUtc.HasValue && reservation.CheckOutDate <= today))
                return null;

            var start = reservation.CheckInDate > today ? reservation.CheckInDate : today;
            var end = reservation.CheckOutDate > start ? reservation.CheckOutDate : start.AddDays(1);
            return (start, end);
        }

        private static void SetAssignedRooms(Reservation reservation, HashSet<int> roomIds, int primaryRoomId)
        {
            reservation.AccommodationUnitId = primaryRoomId;
            foreach (var assignment in reservation.UnitAssignments.Where(item => !roomIds.Contains(item.AccommodationUnitId)).ToList())
                reservation.UnitAssignments.Remove(assignment);
            foreach (var id in roomIds)
            {
                if (!reservation.UnitAssignments.Any(item => item.AccommodationUnitId == id))
                    reservation.UnitAssignments.Add(new ReservationUnitAssignment
                    {
                        ReservationId = reservation.Id,
                        AccommodationUnitId = id
                    });
            }
        }

        public async Task<bool> UpdateReservationStatusAsync(int reservationId, string newStatus,
            IReadOnlyCollection<int>? selectedRoomIds = null, string? expectedStatus = null)
        {
            if (newStatus is not ("Pending" or "Approved" or "Declined" or "Cancelled" or "Completed"))
                return false;

            _database.ChangeTracker.Clear();
            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var reservation = await _database.Reservations
                .Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);

            if (reservation is null)
            {
                return false;
            }

            if (reservation.IsArchived)
            {
                return false;
            }

            if (expectedStatus is not null && reservation.Status != expectedStatus)
                return false;

            if (newStatus == "Approved" && StayDatesPassed(reservation.CheckOutDate, DateOnly.FromDateTime(ManilaNow)))
                return false;

            // A physical stay must go through checkout, not a dropdown status change.
            if (reservation.CheckedInAtUtc.HasValue && !reservation.CheckedOutAtUtc.HasValue && newStatus != reservation.Status)
                return false;
            if (reservation.CheckedOutAtUtc.HasValue && newStatus != "Completed")
                return false;
            if (newStatus == "Completed" && !reservation.CheckedOutAtUtc.HasValue)
                return false;

            if (newStatus == "Approved" && reservation.AccommodationTypeId is (1 or 2 or 3))
            {
                if (selectedRoomIds is not null && (selectedRoomIds.Count == 0 || reservation.CheckedInAtUtc.HasValue))
                    return false;

                var heldIds = AssignedUnitIds(reservation);
                var assignedIds = selectedRoomIds?.ToHashSet() ?? heldIds;
                var (units, blocked) = await GetApprovalRoomAvailabilityAsync(reservation, heldIds, forAssignment: selectedRoomIds is not null);
                var availableUnits = units.Where(unit => !blocked.ContainsKey(unit.Id));
                List<AccommodationUnit> chosenUnits;
                if (assignedIds.Count == 0)
                {
                    var capacity = 0;
                    chosenUnits = [];
                    foreach (var unit in availableUnits)
                    {
                        chosenUnits.Add(unit);
                        capacity += unit.MaximumGuests ?? reservation.GuestCount;
                        if (capacity >= reservation.GuestCount)
                            break;
                    }
                    if (capacity < reservation.GuestCount)
                        return false;
                }
                else
                {
                    chosenUnits = availableUnits.Where(unit => assignedIds.Contains(unit.Id)).ToList();
                    if (chosenUnits.Count != assignedIds.Count ||
                        chosenUnits.Sum(unit => unit.MaximumGuests ?? reservation.GuestCount) < reservation.GuestCount)
                        return false;
                }

                SetAssignedRooms(reservation, chosenUnits.Select(unit => unit.Id).ToHashSet(), chosenUnits[0].Id);
            }

            if (newStatus == "Approved" && reservation.Status != "Approved" &&
                reservation.ApprovalEmailStatus == ApprovalEmailStatus.NotQueued)
            {
                reservation.ApprovalEmailStatus = reservation.GuestAccountId.HasValue
                    ? ApprovalEmailStatus.Queued : ApprovalEmailStatus.NoGuestEmail;
            }
            else if (newStatus != "Approved" && reservation.ApprovalEmailStatus == ApprovalEmailStatus.Queued)
            {
                reservation.ApprovalEmailStatus = ApprovalEmailStatus.NotQueued;
            }

            reservation.Status = newStatus;
            await _database.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }

        internal static bool StayDatesPassed(DateOnly checkout, DateOnly today) => checkout <= today;

        internal static bool CanArchiveRequest(string status, DateOnly checkout, bool isCheckedIn, bool isCheckedOut, DateOnly today) =>
            (!isCheckedIn || isCheckedOut) &&
            (status is "Declined" or "Cancelled" or "Completed" ||
             (status is "Approved" or "Pending") && StayDatesPassed(checkout, today));

        public async Task<bool> SetReservationArchivedAsync(int reservationId, bool isArchived)
        {
            var reservation = await _database.Reservations.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == reservationId);

            if (reservation is null)
            {
                return false;
            }

            if (isArchived && !CanArchiveRequest(reservation.Status, reservation.CheckOutDate,
                reservation.CheckedInAtUtc.HasValue, reservation.CheckedOutAtUtc.HasValue, DateOnly.FromDateTime(ManilaNow)))
            {
                return false;
            }

            return await _database.Reservations.Where(item => item.Id == reservationId &&
                item.IsArchived == reservation.IsArchived && item.Status == reservation.Status &&
                item.CheckedInAtUtc == reservation.CheckedInAtUtc && item.CheckedOutAtUtc == reservation.CheckedOutAtUtc &&
                item.CheckOutDate == reservation.CheckOutDate)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsArchived, isArchived)) == 1;
        }

        private static HashSet<int> AssignedUnitIds(Reservation reservation)
        {
            var ids = reservation.UnitAssignments.Select(item => item.AccommodationUnitId).ToHashSet();
            if (reservation.AccommodationUnitId.HasValue) ids.Add(reservation.AccommodationUnitId.Value);
            return ids;
        }

        public async Task<string?> CheckInAsync(int reservationId)
        {
            _database.ChangeTracker.Clear();
            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var reservation = await _database.Reservations.Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);
            if (reservation is null || reservation.IsArchived || reservation.Status != "Approved")
                return "Only an active, approved request can be checked in.";
            if (reservation.CheckedInAtUtc.HasValue || reservation.CheckedOutAtUtc.HasValue)
                return "This request already has a check-in or checkout record. Refresh the desk.";
            var today = DateOnly.FromDateTime(ManilaNow);
            if (today < reservation.CheckInDate || today >= reservation.CheckOutDate)
                return "Check-in is available during the booked stay dates. Review the dates first.";

            var ids = AssignedUnitIds(reservation);
            if (reservation.AccommodationTypeId is (1 or 2 or 3) && ids.Count == 0)
                return "This request has no assigned room. Confirm its approval to assign a room first.";
            if (ids.Count > 0)
            {
                var (units, blocked) = await GetApprovalRoomAvailabilityAsync(reservation, ids, forAssignment: false, fromDate: today);
                if (ids.Any(id => blocked.ContainsKey(id) || !units.Any(unit => unit.Id == id)))
                    return "An assigned room is unavailable, needs cleaning, or has an overdue guest. Resolve it before check-in.";
            }
            var occupied = await _database.Reservations.AnyAsync(item => item.Id != reservation.Id &&
                item.CheckedInAtUtc != null && item.CheckedOutAtUtc == null &&
                ((item.AccommodationUnitId.HasValue && ids.Contains(item.AccommodationUnitId.Value)) ||
                 item.UnitAssignments.Any(assignment => ids.Contains(assignment.AccommodationUnitId))));
            if (occupied) return "An assigned room still has a checked-in guest. Complete checkout and cleaning first.";
            reservation.CheckedInAtUtc = DateTime.UtcNow;
            await _database.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }

        public async Task<string?> CheckOutAsync(int reservationId)
        {
            _database.ChangeTracker.Clear();
            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var reservation = await _database.Reservations.Include(item => item.UnitAssignments)
                .SingleOrDefaultAsync(item => item.Id == reservationId);
            if (reservation is null || reservation.IsArchived || !reservation.CheckedInAtUtc.HasValue || reservation.CheckedOutAtUtc.HasValue)
                return "Only a currently checked-in guest can be checked out. Refresh the desk.";
            var ids = AssignedUnitIds(reservation);
            var rooms = await _database.AccommodationUnits.Where(unit => ids.Contains(unit.Id)).ToListAsync();
            foreach (var room in rooms) room.NeedsCleaning = true;
            reservation.CheckedOutAtUtc = DateTime.UtcNow;
            reservation.Status = "Completed";
            await _database.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }

        public async Task<string?> MarkRoomReadyAsync(int unitId)
        {
            _database.ChangeTracker.Clear();
            await using var transaction = await _database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var room = await _database.AccommodationUnits.SingleOrDefaultAsync(unit => unit.Id == unitId && unit.IsActive);
            if (room is null) return "This room is no longer active.";
            if (!room.NeedsCleaning) return "This room is already marked ready. Refresh the desk.";
            var occupied = await _database.Reservations.AnyAsync(item => item.CheckedInAtUtc != null && item.CheckedOutAtUtc == null &&
                (item.AccommodationUnitId == unitId || item.UnitAssignments.Any(assignment => assignment.AccommodationUnitId == unitId)));
            if (occupied) return "This room still has a checked-in guest.";
            room.NeedsCleaning = false;
            await _database.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }
    }
}
