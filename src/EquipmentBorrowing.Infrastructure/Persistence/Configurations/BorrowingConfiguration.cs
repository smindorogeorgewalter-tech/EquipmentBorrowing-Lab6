
using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EquipmentBorrowing.Infrastructure.Persistence.Configurations;

public class BorrowingConfiguration : IEntityTypeConfiguration<Borrowing>
{
    public void Configure(EntityTypeBuilder<Borrowing> builder)
    {
        builder.ToTable("Borrowings", table =>
            table.HasCheckConstraint(
                "CK_Borrowings_ExpectedReturnAfterBorrow",
                "\"ExpectedReturnDate\" > \"BorrowDate\""));

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BorrowDate)
            .IsRequired();

        builder.Property(b => b.ExpectedReturnDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(b => b.ReturnedDate)
            .HasColumnType("date")
            .IsRequired(false);

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // One student -> many borrowing records.
        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(b => b.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // One equipment -> many borrowing records over time.
        builder.HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(b => b.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.Status);

        // An equipment item can have only one active borrowing.
        builder.HasIndex(b => b.EquipmentId)
            .IsUnique()
            .HasDatabaseName("IX_Borrowings_EquipmentId_Active")
            .HasFilter("\"Status\" = 'Active'");
    }
}
