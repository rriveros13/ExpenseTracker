namespace ExpenseTracker.Infrastructure.DemoData;

/// <summary>Demo accounts and expenses for local runs and reviews. Bound from the "DemoData" section; off by default.</summary>
public sealed class DemoDataOptions
{
    public const string SectionName = "DemoData";

    public bool Enabled { get; set; }

    /// <summary>Password shared by every demo account. Demo only, documented in the README.</summary>
    public string Password { get; set; } = string.Empty;
}
