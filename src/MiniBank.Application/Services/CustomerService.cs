using MiniBank.Application.Abstractions;
using MiniBank.Application.Common;
using MiniBank.Application.Dtos;
using MiniBank.Domain.Entities;

namespace MiniBank.Application.Services;

public sealed class CustomerService(
    ICustomerRepository customers, IAccountRepository accounts, IUnitOfWork unitOfWork)
{
    public async Task<CustomerDto> CreateAsync(string fullName, string email, CancellationToken ct = default)
    {
        var customer = Customer.Create(fullName, email); // kurallar entity içinde

        if (await customers.EmailExistsAsync(customer.Email, ct))
            throw new ConflictException("Bu e-posta adresiyle kayıtlı bir müşteri zaten var.");

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(ct);
        return CustomerDto.From(customer, []);
    }

    public async Task<CustomerDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var customer = await customers.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Müşteri bulunamadı: {id}");
        var customerAccounts = await accounts.GetByCustomerAsync(id, ct);
        return CustomerDto.From(customer, customerAccounts);
    }
}
