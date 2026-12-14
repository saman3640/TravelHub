using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Entities;
using TravelHub.Organization.Domain.Ids;
using TravelHub.Organization.Domain.ValueObjects;

namespace Organization.Infrastructure.Configurations;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");

        // Strongly typed id -> uuid. ValueGeneratedNever: the domain decides the id.
        builder.Property(tenant => tenant.Id)
            .HasConversion(id => id.Value, value => new TenantId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(tenant => tenant.GsaId)
            .HasConversion(id => id.Value, value => new GsaId(value))
            .HasColumnName("gsa_id")
            .IsRequired();

        builder.HasIndex(tenant => tenant.GsaId).HasDatabaseName("ix_tenants_gsa_id");

        // Value object stored in the same row: no separate table, no identity.
        builder.OwnsOne(tenant => tenant.Code, code =>
        {
            code.Property(value => value.Value)
                .HasColumnName("code")
                .HasMaxLength(20)
                .IsRequired();
        });

        builder.Property(tenant => tenant.Name)
            .HasColumnName("name")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(tenant => tenant.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(tenant => tenant.ClosedOn).HasColumnName("closed_on");

        builder.OwnsOne(tenant => tenant.ContactInfo, contact =>
        {
            contact.Property(value => value.Email).HasColumnName("email").HasMaxLength(256).IsRequired();
            contact.Property(value => value.Phone).HasColumnName("phone").HasMaxLength(32).IsRequired();
            contact.Property(value => value.Address).HasColumnName("address").HasMaxLength(256).IsRequired();
        });

        // The users collection is a separate table but owned by the aggregate:
        // no repository and no navigation from outside the Tenant.
        builder.OwnsMany(tenant => tenant.Users, users =>
        {
            users.ToTable("organization_users");
            users.WithOwner().HasForeignKey("tenant_id");

            users.Property(user => user.Id)
                .HasConversion(id => id.Value, value => new OrganizationUserId(value))
                .HasColumnName("id")
                .ValueGeneratedNever();

            users.HasKey(user => user.Id);
            users.Property(user => user.Email).HasColumnName("email").HasMaxLength(256).IsRequired();
            users.Property(user => user.DisplayName).HasColumnName("display_name").HasMaxLength(128).IsRequired();
            users.Property(user => user.IsActive).HasColumnName("is_active").IsRequired();

            users.HasIndex("tenant_id", nameof(OrganizationUser.Email))
                .IsUnique()
                .HasDatabaseName("ux_organization_users_tenant_email");
        });

        // Not persisted: a domain event lives only until the caller publishes it.
        builder.Ignore(tenant => tenant.DomainEvents);
        builder.Ignore(tenant => tenant.Version);
        builder.Ignore(tenant => tenant.RowVersion);
    }
}

public sealed class GsaConfiguration : IEntityTypeConfiguration<Gsa>
{
    public void Configure(EntityTypeBuilder<Gsa> builder)
    {
        builder.ToTable("gsas");

        builder.Property(gsa => gsa.Id)
            .HasConversion(id => id.Value, value => new GsaId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(gsa => gsa.Name).HasColumnName("name").HasMaxLength(128).IsRequired();
        builder.Property(gsa => gsa.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(gsa => gsa.IsActive).HasColumnName("is_active").IsRequired();

        builder.HasIndex(gsa => gsa.Code).IsUnique().HasDatabaseName("ux_gsas_code");

        builder.Ignore(gsa => gsa.DomainEvents);
        builder.Ignore(gsa => gsa.Version);
        builder.Ignore(gsa => gsa.RowVersion);
    }
}
