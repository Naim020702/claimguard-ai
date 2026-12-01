using ClaimGuard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimGuard.Infrastructure.Persistence.Configurations;

public sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("Policies");

        builder.HasKey(policy => policy.Id);

        builder.Property(policy => policy.PolicyNumber)
            .IsRequired()
            .HasMaxLength(32);

        builder.HasIndex(policy => policy.PolicyNumber)
            .IsUnique();

        builder.Property(policy => policy.CustomerName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(policy => policy.DeviceModel)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(policy => policy.RegisteredImei)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(policy => policy.RegisteredImei);

        builder.Property(policy => policy.StartDateUtc)
            .IsRequired();

        builder.Property(policy => policy.ExpirationDateUtc)
            .IsRequired();

        builder.Property(policy => policy.IsActive)
            .IsRequired();

        builder.HasMany(policy => policy.Claims)
            .WithOne(claim => claim.Policy)
            .HasForeignKey(claim => claim.PolicyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
