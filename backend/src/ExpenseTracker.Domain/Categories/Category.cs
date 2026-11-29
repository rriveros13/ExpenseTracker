namespace ExpenseTracker.Domain.Categories;

/// <summary>Entry of the fixed category catalog (reference data created with the schema).</summary>
public sealed record Category(Guid Id, string Name);
