using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Customer master (consignors, consignees and billing parties).
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="ICustomerRepository"/>.
/// </summary>
public class CustomerService : ICustomerService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Customer>();

    private readonly ICustomerRepository _customerRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public CustomerService(ICustomerRepository customerRepository, IRoleAccess access, IRecordUsage usage)
    {
        _customerRepository = customerRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Customer>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _customerRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Customer>> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(customer.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _customerRepository.PrepareForSave(customer);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _customerRepository.ExistsAsync(customer.Id, ct))
            return Result.Conflict("This customer already exists.");

        if (await CodeIsUsedAsync(customer, ct))
            return CodeIsUsed(customer);

        var saved = await _customerRepository.AddAsync(customer, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(customer);

        return Result.Ok(customer, "Customer created.");
    }

    public async Task<Result<Customer>> UpdateAsync(string id, Customer customer, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(customer.Id) && customer.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        customer.Id = id;

        var problem = _customerRepository.PrepareForSave(customer);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await CodeIsUsedAsync(customer, ct))
            return CodeIsUsed(customer);

        var saved = await _customerRepository.UpdateAsync(customer, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(customer);

        return Result.Ok(customer, "Customer updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _customerRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _customerRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Customer deleted.");
    }

    /// <summary>Customer code must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> CodeIsUsedAsync(Customer customer, CancellationToken ct)
    {
        if (customer.Code == "")
            return false;

        return await _customerRepository.CodeExistsAsync(customer.Code, exceptId: customer.Id, ct);
    }

    private static Failure CodeIsUsed(Customer customer) =>
        Result.Conflict($"Customer code '{customer.Code}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with customer records.");

    private static Failure NotFound() =>
        Result.NotFound("Customer not found.");
}
