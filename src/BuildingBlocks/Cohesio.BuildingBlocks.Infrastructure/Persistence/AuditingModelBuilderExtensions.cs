using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Reusable EF Core configuration helpers for standard Cohesio audit columns.
/// </summary>
public static class AuditingModelBuilderExtensions
{
    public static void ConfigureAuditMetadata<TEntity, TId>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : BaseEntity<TId>
        where TId : struct, IStronglyTypedId
    {
        ConfigureAuditMetadataInternal(builder);
    }

    /// <summary>Configures standard Cohesio UTC audit columns for any <see cref="IAuditableEntity"/>.</summary>
    public static void ConfigureAuditMetadata<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class, IAuditableEntity
    {
        ConfigureAuditMetadataInternal(builder);
    }

    private static void ConfigureAuditMetadataInternal<TEntity>(EntityTypeBuilder<TEntity> builder)
        where TEntity : class, IAuditableEntity
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Property(entity => entity.CreatedAtUtc)
            .IsRequired();

        builder.Property(entity => entity.ModifiedAtUtc);

        builder.OwnsOne(entity => entity.CreatedBy, actor =>
        {
            actor.Property(x => x.ActorId).HasColumnName("created_by_actor_id");
            actor.Property(x => x.ActorType).HasConversion<string>().HasMaxLength(32).HasColumnName("created_by_actor_type");
            actor.Property(x => x.IdentityContext).HasConversion<string>().HasMaxLength(32).HasColumnName("created_by_identity_context");
            actor.Property(x => x.ContextId).HasColumnName("created_by_context_id");
        });

        builder.OwnsOne(entity => entity.ModifiedBy, actor =>
        {
            actor.Property(x => x.ActorId).HasColumnName("modified_by_actor_id");
            actor.Property(x => x.ActorType).HasConversion<string>().HasMaxLength(32).HasColumnName("modified_by_actor_type");
            actor.Property(x => x.IdentityContext).HasConversion<string>().HasMaxLength(32).HasColumnName("modified_by_identity_context");
            actor.Property(x => x.ContextId).HasColumnName("modified_by_context_id");
        });
    }
}
