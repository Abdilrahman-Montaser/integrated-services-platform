using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;

namespace TadweerHub.DAL.Configurations
{
    public class DisputeConfigurations : IEntityTypeConfiguration<Dispute>
    {
        public void Configure(EntityTypeBuilder<Dispute> builder)
        {
            builder.ToTable("Disputes");

            builder.HasKey(d => d.DisputeId);

            builder.Property(d => d.Reason)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(d => d.Description)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(d => d.EvidenceUrl)
                .HasMaxLength(500);

            builder.Property(d => d.ResolutionNote)
                .HasMaxLength(1000);

            builder.Property(d => d.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .HasDefaultValue(DisputeStatus.Open);

            builder.Property(d => d.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            builder.HasIndex(d => d.OrderId)
                .IsUnique();

            builder.HasOne(d => d.Order)
                   .WithMany()
                   .HasForeignKey(d => d.OrderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.RaisedByUser)
                   .WithMany()
                   .HasForeignKey(d => d.RaisedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}