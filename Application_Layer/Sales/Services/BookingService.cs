using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Application_Layer.Security;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Services;

/// <summary>
/// Bookings (orders) taken from customers.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IBookingRepository"/>.
/// </summary>
public class BookingService : IBookingService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Booking>();

    private readonly IBookingRepository _bookingRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public BookingService(IBookingRepository bookingRepository, IRoleAccess access, IRecordUsage usage)
    {
        _bookingRepository = bookingRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Booking>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _bookingRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Booking>> CreateAsync(Booking booking, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(booking.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _bookingRepository.PrepareForSave(booking);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _bookingRepository.ExistsAsync(booking.Id, ct))
            return Result.Conflict("This booking already exists.");

        if (await BookingNoIsUsedAsync(booking, ct))
            return BookingNoIsUsed(booking);

        var saved = await _bookingRepository.AddAsync(booking, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return BookingNoIsUsed(booking);

        return Result.Ok(booking, "Booking created.");
    }

    public async Task<Result<Booking>> UpdateAsync(string id, Booking booking, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(booking.Id) && booking.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        booking.Id = id;

        var problem = _bookingRepository.PrepareForSave(booking);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await BookingNoIsUsedAsync(booking, ct))
            return BookingNoIsUsed(booking);

        var saved = await _bookingRepository.UpdateAsync(booking, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return BookingNoIsUsed(booking);

        return Result.Ok(booking, "Booking updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _bookingRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _bookingRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Booking deleted.");
    }

    /// <summary>Booking number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> BookingNoIsUsedAsync(Booking booking, CancellationToken ct)
    {
        if (booking.BookingNo == "")
            return false;

        return await _bookingRepository.BookingNoExistsAsync(booking.BookingNo, exceptId: booking.Id, ct);
    }

    private static Failure BookingNoIsUsed(Booking booking) =>
        Result.Conflict($"Booking number '{booking.BookingNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with booking records.");

    private static Failure NotFound() =>
        Result.NotFound("Booking not found.");
}
