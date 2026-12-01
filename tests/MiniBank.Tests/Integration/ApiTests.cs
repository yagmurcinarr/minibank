using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using MiniBank.Application.Dtos;

namespace MiniBank.Tests.Integration;

/// <summary>API'yi HTTP üzerinden, gerçek veritabanıyla uçtan uca test eder.</summary>
[Collection(ApiCollection.Name)]
public class ApiTests(MiniBankApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<CustomerDto> CreateCustomerAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/customers",
            new { fullName = "Test Müşteri", email = $"{Guid.NewGuid():N}@ornek.com" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerDto>())!;
    }

    private async Task<string> OpenAccountAsync(Guid customerId, decimal initialDeposit = 0)
    {
        var response = await _client.PostAsJsonAsync("/api/accounts", new { customerId });
        var account = (await response.Content.ReadFromJsonAsync<AccountDto>())!;
        if (initialDeposit > 0)
            (await _client.PostAsJsonAsync($"/api/accounts/{account.AccountNumber}/deposit",
                new { amount = initialDeposit })).EnsureSuccessStatusCode();
        return account.AccountNumber;
    }

    private async Task<decimal> BalanceAsync(string accountNumber) =>
        (await _client.GetFromJsonAsync<AccountDto>($"/api/accounts/{accountNumber}"))!.Balance;

    [Fact]
    public async Task CreateCustomer_DuplicateEmail_Returns409()
    {
        var body = new { fullName = "Ali Veli", email = $"{Guid.NewGuid():N}@ornek.com" };
        (await _client.PostAsJsonAsync("/api/customers", body)).EnsureSuccessStatusCode();

        var second = await _client.PostAsJsonAsync("/api/customers", body);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task OpenAccount_GeneratesNumber_AndShowsUnderCustomer()
    {
        var customer = await CreateCustomerAsync();
        var number = await OpenAccountAsync(customer.Id);

        Assert.Matches(@"^MB\d{10}$", number);
        var reloaded = await _client.GetFromJsonAsync<CustomerDto>($"/api/customers/{customer.Id}");
        Assert.Contains(reloaded!.Accounts, a => a.AccountNumber == number);
    }

    [Fact]
    public async Task Withdraw_MoreThanBalance_Returns422WithProblemDetails()
    {
        var customer = await CreateCustomerAsync();
        var number = await OpenAccountAsync(customer.Id, 100m);

        var response = await _client.PostAsJsonAsync($"/api/accounts/{number}/withdraw", new { amount = 500m });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("Yetersiz bakiye", problem!.Detail);
        Assert.Equal(100m, await BalanceAsync(number));
    }

    [Fact]
    public async Task UnknownAccount_Returns404()
    {
        var response = await _client.GetAsync("/api/accounts/MB0000000000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Transfer_UpdatesBothBalances_AndHistory()
    {
        var customer = await CreateCustomerAsync();
        var from = await OpenAccountAsync(customer.Id, 1000m);
        var to = await OpenAccountAsync(customer.Id);

        var response = await _client.PostAsJsonAsync("/api/transfers",
            new { fromAccountNumber = from, toAccountNumber = to, amount = 250.75m, description = "kira" });
        response.EnsureSuccessStatusCode();

        Assert.Equal(749.25m, await BalanceAsync(from));
        Assert.Equal(250.75m, await BalanceAsync(to));

        var history = (await _client.GetFromJsonAsync<List<TransactionDto>>($"/api/accounts/{from}/transactions"))!;
        Assert.Equal(["TransferOut", "Deposit"], history.Select(t => t.Type)); // en yeni önce
        Assert.Equal(to, history[0].CounterpartyAccountNumber);
    }

    [Fact]
    public async Task Transfer_WithSameIdempotencyKey_HappensOnce()
    {
        var customer = await CreateCustomerAsync();
        var from = await OpenAccountAsync(customer.Id, 100m);
        var to = await OpenAccountAsync(customer.Id);
        var key = Guid.NewGuid().ToString();

        HttpResponseMessage last = null!;
        for (var i = 0; i < 3; i++)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers")
            {
                Content = JsonContent.Create(new { fromAccountNumber = from, toAccountNumber = to, amount = 30m }),
            };
            request.Headers.Add("Idempotency-Key", key);
            last = await _client.SendAsync(request);
            last.EnsureSuccessStatusCode();
        }

        Assert.Equal("true", last.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(70m, await BalanceAsync(from));
    }
}
