using Application_Layer.Tenancy.Interfaces;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Tenancy;

/// <summary>No tenant conditions appear here on purpose: AppDbContext adds them to every query.</summary>
public class BranchRepository : IBranchRepository
{
    private readonly AppDbContext _db;

    public BranchRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<BranchMaster>> GetAllAsync(CancellationToken ct = default) =>
        _db.BranchMaster.AsNoTracking().OrderBy(b => b.BranchName).ToListAsync(ct);

    public Task<BranchMaster?> GetByPublicIdAsync(string publicId, CancellationToken ct = default) =>
        _db.BranchMaster.FirstOrDefaultAsync(b => b.PublicId == publicId, ct);

    public Task<bool> PublicIdExistsAsync(string publicId, CancellationToken ct = default) =>
        _db.BranchMaster.AnyAsync(b => b.PublicId == publicId, ct);

    public Task<bool> CodeExistsAsync(string branchCode, int? excludeBranchId, CancellationToken ct = default) =>
        _db.BranchMaster.AnyAsync(b => b.BranchCode == branchCode && b.BranchId != excludeBranchId, ct);

    public async Task AddAsync(BranchMaster branch, CancellationToken ct = default) =>
        await _db.BranchMaster.AddAsync(branch, ct);

    public void Remove(BranchMaster branch) => _db.BranchMaster.Remove(branch);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
