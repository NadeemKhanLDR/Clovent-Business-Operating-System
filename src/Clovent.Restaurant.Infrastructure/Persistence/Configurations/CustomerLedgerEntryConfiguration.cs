using Clovent.Restaurant.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clovent.Restaurant.Infrastructure.Persistence.Configurations;

/// <summary>EF Core mapping for <see cref="CustomerLedgerEntry"/>.</summary>
internal sealed class CustomerLedgerEntryConfiguration : IEntityTypeConfiguration<CustomerLedgerEntry>
{
    public void Configure(EntityTypeBuilder<CustomerLedgerEntry> builder)
    {
        builder.ToTable("CustomerLedgerEntries", "Restaurant", t => {
            t.HasTrigger("TR_CustomerLedgerEntries_CompanyImmutable");
            t.HasTrigger("TR_CustomerLedgerEntries_NoDelete");
            t.UseSqlOutputClause(false);
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.CompanyId);
        builder.HasIndex(e => new { e.CompanyId, e.CustomerId });
        builder.Property(e => e.Id)
            .HasConversion(ValueConverters.CustomerLedgerEntryIdConverter)
            .ValueGeneratedNever();

        builder.Property(e => e.CustomerId)
            .HasConversion(ValueConverters.CustomerIdConverter)
            .IsRequired();
        builder.HasIndex(e => e.CustomerId);

        // Order new customer and opening-ledger inserts within one EF save.
        // The ownership migration enforces the stronger (CompanyId, CustomerId) constraint in SQL Server.
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(e => e.Date).IsRequired();
        builder.Property(e => e.Reference).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(500).IsRequired();
        builder.Property(e => e.Debit).HasPrecision(18, 2);
        builder.Property(e => e.Credit).HasPrecision(18, 2);
        builder.Property(e => e.RunningBalance).HasPrecision(18, 2);

        builder.Property(e => e.ShiftId)
            .HasConversion(ValueConverters.NullableShiftIdConverter)
            .IsRequired(false);
        builder.HasIndex(e => e.ShiftId);

        builder.Property(e => e.PaymentMethod)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.HasIndex(e => e.CollectionAttemptId).IsUnique()
            .HasFilter("[CollectionAttemptId] IS NOT NULL");

        builder.Ignore(e => e.DomainEvents);
    }
}
