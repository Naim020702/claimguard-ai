using ClaimGuard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimGuard.Infrastructure.Persistence.Configurations;

public sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("Claims");

        builder.HasKey(claim => claim.Id);

        builder.Property(claim => claim.ClaimNumber)
            .IsRequired()
            .HasMaxLength(32);

        builder.HasIndex(claim => claim.ClaimNumber)
            .IsUnique();

        builder.Property(claim => claim.ReportedImei)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(claim => claim.IncidentDescription)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(claim => claim.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(claim => claim.ErrorCode)
            .HasMaxLength(64);

        builder.Property(claim => claim.ErrorDetail)
            .HasMaxLength(1000);

        builder.Property(claim => claim.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(claim => new { claim.Status, claim.CreatedAtUtc });

        builder.HasMany(claim => claim.AuditLogs)
            .WithOne(auditLog => auditLog.Claim)
            .HasForeignKey(auditLog => auditLog.ClaimId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
