using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniBank.Application.Idempotency;
using MiniBank.Domain.Entities;

namespace MiniBank.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.FullName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(200).IsRequired();
        builder.HasIndex(c => c.Email).IsUnique(); // aynı e-postayla iki müşteri olmaz

        builder.HasMany(c => c.Accounts)
            .WithOne()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict); // hesabı olan müşteri silinemez
        builder.Navigation(c => c.Accounts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.AccountNumber).HasMaxLength(26).IsRequired();
        builder.HasIndex(a => a.AccountNumber).IsUnique();
        builder.Property(a => a.Currency).HasMaxLength(3).IsRequired();

        // numeric(18,2): kuruş hassasiyetinde, yuvarlama hatası olmayan sabit noktalı sayı
        builder.Property(a => a.Balance).HasPrecision(18, 2);

        // PostgreSQL'in her satırda tuttuğu xmin sistem sütunu eşzamanlılık belirteci olarak kullanılır
        builder.Property(a => a.Version).IsRowVersion();
    }
}

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20); // okunabilir: "Deposit"
        builder.Property(t => t.Amount).HasPrecision(18, 2);
        builder.Property(t => t.BalanceAfter).HasPrecision(18, 2);
        builder.Property(t => t.CounterpartyAccountNumber).HasMaxLength(26);
        builder.Property(t => t.Description).HasMaxLength(250);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict); // geçmiş hareketler silinmez

        // Hesap dökümü "bu hesabın hareketleri, en yeniden eskiye" diye sorgulanır
        builder.HasIndex(t => new { t.AccountId, t.CreatedAt });
    }
}

public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Key); // birincil anahtar = aynı anahtar iki kez eklenemez
        builder.Property(r => r.Key).HasMaxLength(100);
        builder.Property(r => r.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(r => r.ResponseJson).HasColumnType("jsonb").IsRequired();
    }
}
