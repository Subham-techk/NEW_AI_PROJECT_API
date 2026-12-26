using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Business_Layer.Sales;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Sales;

/// <summary>
/// LINQ queries on the Bookings table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class BookingRepository : IBookingRepository
{
    private readonly AppDbContext _db;

    public BookingRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Booking>> GetAllAsync(CancellationToken ct = default) =>
        _db.Bookings
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Bookings.AnyAsync(row => row.Id == id, ct);

    public Task<bool> BookingNoExistsAsync(string bookingNo, string exceptId, CancellationToken ct = default) =>
        _db.Bookings.AnyAsync(row => row.BookingNo == bookingNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Booking booking) =>
        RecordRules.Clean(_db, booking);

    public async Task<SaveResult> AddAsync(Booking booking, CancellationToken ct = default)
    {
        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (RecordRules.IsDuplicateKey(ex))
        {
            return SaveResult.Duplicate;
        }

        return SaveResult.Saved;
    }

    public async Task<SaveResult> UpdateAsync(Booking booking, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        booking.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Bookings.Update(booking);
        entry.Property(ErpModel.CreatedDate).IsModified = false;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // No row was updated: the record is not there, or it belongs to another company.
            return SaveResult.NotFound;
        }
        catch (DbUpdateException ex) when (RecordRules.IsDuplicateKey(ex))
        {
            return SaveResult.Duplicate;
        }

        return SaveResult.Saved;
    }

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        _db.Bookings.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
