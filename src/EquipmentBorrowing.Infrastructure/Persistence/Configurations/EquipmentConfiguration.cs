
using EquipmentBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EquipmentBorrowing.Infrastructure.Persistence.Configurations;

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("Equipment", table =>
        {
            table.HasCheckConstraint(
                "CK_Equipment_Identifier_Normalized",
                "length(btrim(\"EquipmentIdentifier\")) > 0 AND \"EquipmentIdentifier\" = upper(btrim(\"EquipmentIdentifier\"))");

            table.HasCheckConstraint(
                "CK_Equipment_Name_NotBlank",
                "length(btrim(\"Name\")) > 0");

            table.HasCheckConstraint(
                "CK_Equipment_Description_NotBlank",
                "\"Description\" IS NULL OR length(btrim(\"Description\")) > 0");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.EquipmentIdentifier)
            .IsRequired();

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Description)
            .IsRequired(false);

        builder.Property(e => e.IsAvailable)
            .IsRequired();

        builder.HasIndex(e => e.EquipmentIdentifier)
            .IsUnique()
            .HasDatabaseName("IX_Equipment_EquipmentIdentifier");

        // Multiple physical items may share the same descriptive name.
        builder.HasIndex(e => e.Name);
    }
}
