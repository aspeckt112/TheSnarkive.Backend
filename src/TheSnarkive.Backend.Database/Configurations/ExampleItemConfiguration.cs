using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Database.Configurations;

internal sealed class ExampleItemConfiguration : IEntityTypeConfiguration<ExampleItem>
{
    public void Configure(EntityTypeBuilder<ExampleItem> builder)
    {
        _ = builder.ToTable("example_items", "public");
        _ = builder.HasKey(item => item.Id).HasName("pk_example_items");
        _ = builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        _ = builder.Property(item => item.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
    }
}