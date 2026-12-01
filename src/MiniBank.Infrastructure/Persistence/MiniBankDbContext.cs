using Microsoft.EntityFrameworkCore;
using MiniBank.Domain.Entities;

namespace MiniBank.Infrastructure.Persistence;

/// <summary>EF Core veritabanı bağlamı: tablolar ve eşlemeler (mapping) burada tanımlanır.</summary>
public class MiniBankDbContext(DbContextOptions<MiniBankDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Her varlığın ayarları ayrı bir sınıfta (Configurations klasörü)
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MiniBankDbContext).Assembly);
    }
}
