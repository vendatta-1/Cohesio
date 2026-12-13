namespace Cohesio.BuildingBlocks.Domain.Identifiers;
/// <summary>
/// Represents a strongly typed identifier backed by a Guid.
/// </summary>
public interface IStronglyTypedId
{
    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
}