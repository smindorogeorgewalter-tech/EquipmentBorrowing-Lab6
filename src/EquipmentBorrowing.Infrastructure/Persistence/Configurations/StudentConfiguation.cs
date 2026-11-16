
using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EquipmentBorrowing.Infrastructure.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students", table =>
        {
            table.HasCheckConstraint(
                "CK_Students_ActiveBorrowings",
                $"\"ActiveBorrowings\" >= 0 AND \"ActiveBorrowings\" <= {Student.MaxBorrowings}");

            table.HasCheckConstraint(
                "CK_Students_StudentNumber_Normalized",
                "length(btrim(\"StudentNumber\")) > 0 AND \"StudentNumber\" = upper(btrim(\"StudentNumber\"))");

            table.HasCheckConstraint(
                "CK_Students_Name_NotBlank",
                "length(btrim(\"Name\")) > 0");

            table.HasCheckConstraint(
                "CK_Students_Contact_NotBlank",
                "\"ContactInformation\" IS NULL OR length(btrim(\"ContactInformation\")) > 0");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.StudentNumber)
            .IsRequired();

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.ContactInformation)
            .IsRequired(false);

        builder.Property(s => s.IsAllowedToBorrow)
            .IsRequired();

        builder.Property(s => s.ActiveBorrowings)
            .IsRequired();

        builder.HasIndex(s => s.StudentNumber)
            .IsUnique()
            .HasDatabaseName("IX_Students_StudentNumber");

        builder.HasIndex(s => s.Name);
    }
}
