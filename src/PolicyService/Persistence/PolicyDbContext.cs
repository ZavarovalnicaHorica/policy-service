using Microsoft.EntityFrameworkCore;

namespace PolicyService.Persistence;

internal sealed class PolicyDbContext(DbContextOptions<PolicyDbContext> options) : DbContext(options)
{
    public DbSet<Policy> Policies => Set<Policy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Policy>(policy =>
        {
            policy.ToTable("policies");
            policy.HasKey(entry => entry.Number);
            policy.HasIndex(entry => entry.HolderId);
            policy.Property(entry => entry.Number).HasColumnName("number");
            policy.Property(entry => entry.HolderId).HasColumnName("holder_id");
            policy.Property(entry => entry.HolderName).HasColumnName("holder_name");
            policy.Property(entry => entry.Type).HasColumnName("type");
            policy.Property(entry => entry.Product).HasColumnName("product");
            policy.Property(entry => entry.Coverage).HasColumnName("coverage");
            policy.Property(entry => entry.CoveredCodes).HasColumnName("covered_codes");
            policy.Property(entry => entry.ExcludedCodes).HasColumnName("excluded_codes");
            policy.Property(entry => entry.Limit).HasColumnName("limit").HasPrecision(18, 2);
            policy.Property(entry => entry.Deductible).HasColumnName("deductible").HasPrecision(18, 2);
            policy.Property(entry => entry.ValidFrom).HasColumnName("valid_from");
            policy.Property(entry => entry.ValidTo).HasColumnName("valid_to");
        });
    }
}
