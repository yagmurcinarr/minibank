using System.Net;
using System.Net.Http.Json;
using MiniBank.Application.Dtos;

namespace MiniBank.Tests.Integration;

/// <summary>Aynı anda gelen isteklerde bakiyenin bozulmadığını gerçek PostgreSQL ile doğrular.</summary>
[Collection(ApiCollection.Name)]
public class ConcurrencyTests(MiniBankApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> OpenFundedAccountAsync(Guid customerId, decimal amount)
    {
        var account = await (await _client.PostAsJsonAsync("/api/accounts", new { customerId }))
            .Content.ReadFromJsonAsync<AccountDto>();
        (await _client.PostAsJsonAsync($"/api/accounts/{account!.AccountNumber}/deposit", new { amount }))
            .EnsureSuccessStatusCode();
        return account.AccountNumber;
    }

    private async Task<Guid> NewCustomerAsync() =>
        (await (await _client.PostAsJsonAsync("/api/customers",
            new { fullName = "Eşzamanlı Test", email = $"{Guid.NewGuid():N}@ornek.com" }))
            .Content.ReadFromJsonAsync<CustomerDto>())!.Id;

    private async Task<decimal> BalanceAsync(string n) =>
        (await _client.GetFromJsonAsync<AccountDto>($"/api/accounts/{n}"))!.Balance;

    [Fact]
    public async Task ParallelWithdrawals_NeverOverdraw()
    {
        var number = await OpenFundedAccountAsync(await NewCustomerAsync(), 1000m);

        // 1000 TL'den aynı anda 20 x 100 TL çekme
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            _client.PostAsJsonAsync($"/api/accounts/{number}/withdraw", new { amount = 100m })));

        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(0m, await BalanceAsync(number));
    }

    [Fact]
    public async Task OppositeTransfers_NoDeadlock_AndTotalPreserved()
    {
        var customer = await NewCustomerAsync();
        var a = await OpenFundedAccountAsync(customer, 500m);
        var b = await OpenFundedAccountAsync(customer, 500m);

        // A→B ve B→A transferleri karışık ve aynı anda
        var responses = await Task.WhenAll(Enumerable.Range(0, 30).Select(i =>
            _client.PostAsJsonAsync("/api/transfers", new
            {
                fromAccountNumber = i % 2 == 0 ? a : b,
                toAccountNumber = i % 2 == 0 ? b : a,
                amount = 7.5m,
            })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1000m, await BalanceAsync(a) + await BalanceAsync(b)); // para yoktan var/yok olmaz
    }
}
