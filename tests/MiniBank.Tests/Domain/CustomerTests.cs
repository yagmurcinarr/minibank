using MiniBank.Domain.Entities;
using MiniBank.Domain.Exceptions;

namespace MiniBank.Tests.Domain;

public class CustomerTests
{
    [Fact]
    public void Create_TrimsName_AndLowercasesEmail()
    {
        var customer = Customer.Create("  Ayşe Yılmaz ", " Ayse@Ornek.COM ");

        Assert.Equal("Ayşe Yılmaz", customer.FullName);
        Assert.Equal("ayse@ornek.com", customer.Email);
        Assert.NotEqual(Guid.Empty, customer.Id);
    }

    [Theory]
    [InlineData("A", "a@b.com")]   // ad çok kısa
    [InlineData("Ali Veli", "abc")] // @ yok
    [InlineData("Ali Veli", "@b.com")]
    [InlineData("Ali Veli", "a@")]
    public void Create_RejectsInvalidInput(string name, string email)
    {
        Assert.Throws<ValidationException>(() => Customer.Create(name, email));
    }
}
