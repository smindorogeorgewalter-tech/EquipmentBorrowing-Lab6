using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EquipmentBorrowing.Infrastructure.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students", t => t.HasCheckConstraint(
            "CK_Students_ActiveBorrowings",
            $"ActiveBorrowings >= 0 AND ActiveBorrowings <= {Student.MaxBorrowings}"));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.IsAllowedToBorrow).IsRequired();
        builder.Property(s => s.ActiveBorrowings).IsRequired();
        builder.HasIndex(s => s.Name);
    }
}