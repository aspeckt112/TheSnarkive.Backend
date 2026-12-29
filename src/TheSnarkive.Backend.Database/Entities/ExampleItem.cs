namespace TheSnarkive.Backend.Database.Entities;

/// <summary>Represents an example item stored in PostgreSQL.</summary>
public sealed class ExampleItem
{
    /// <summary>Gets or sets the item identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets the item name.</summary>
    public required string Name { get; set; }
}