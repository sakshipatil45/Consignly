using Consignly.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Consignly.Infrastructure;

internal sealed class ConsignmentConfiguration : IEntityTypeConfiguration<Consignment>
{
    public void Configure(EntityTypeBuilder<Consignment> builder)
    {
        builder.ToTable("Consignments");
        builder.HasKey(consignment => consignment.Id);

        builder.Property(consignment => consignment.TrackingNumber)
            .HasMaxLength(64)
            .IsRequired();
        builder.HasIndex(consignment => consignment.TrackingNumber)
            .IsUnique()
            .HasDatabaseName("IX_Consignments_TrackingNumber");

        builder.Property(consignment => consignment.SenderName).HasMaxLength(120).IsRequired();
        builder.Property(consignment => consignment.SenderContact).HasMaxLength(120).IsRequired();
        builder.Property(consignment => consignment.RecipientName).HasMaxLength(120).IsRequired();
        builder.Property(consignment => consignment.RecipientContact).HasMaxLength(120).IsRequired();
        builder.Property(consignment => consignment.PickupAddress).HasMaxLength(500).IsRequired();
        builder.Property(consignment => consignment.DeliveryAddress).HasMaxLength(500).IsRequired();
        builder.Property(consignment => consignment.PackageDescription).HasMaxLength(1000).IsRequired();
        builder.Property(consignment => consignment.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(consignment => consignment.CreatedAtUtc).IsRequired();
        builder.Property(consignment => consignment.UpdatedAtUtc).IsRequired();
    }
}
