using ClaimGuard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimGuard.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(auditLog => auditLog.Id);

        builder.Property(auditLog => auditLog.Action)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(auditLog => auditLog.PerformedBy)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(auditLog => auditLog.Details)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(auditLog => auditLog.TimestampUtc)
            .IsRequired();

        builder.HasIndex(auditLog => auditLog.TimestampUtc);
    }
}
