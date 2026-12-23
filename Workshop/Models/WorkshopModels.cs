using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Models;

/// <summary>A staff member resolved from an authenticated account and its existing Person record.</summary>
public record Viewer(string Name, int DepartmentId, string Department, string Role);

/// <summary>Each budget ID identifies one department and fiscal year. Monetary values use decimal QAR.</summary>
public record Budget(int Id, int DepartmentId, string Department, int Year, decimal Allocation);
/// <summary>An expenditure may come from a request or from the original set of historical transactions.</summary>
public record Payment(int BudgetId, DateOnly Date, string Description, decimal Amount, int? RequisitionId = null);

/// <summary>The decision recorded by the approval workflow.</summary>
public enum Stage { Pending, Approved, Rejected }

/// <summary>Editable form fields. The form and the ledger both use these validation attributes.</summary>
public class Draft
{
    public static readonly string[] Categories = ["Equipment", "Learning", "Operations", "Software", "Facilities"];

    [Required, StringLength(100, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required, StringLength(1500, MinimumLength = 10)]
    public string Purpose { get; set; } = "";

    [Required]
    public string Category { get; set; } = "";

    [Range(typeof(decimal), "0.01", "999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }
}

/// <summary>Fields submitted by a finance officer to move allocation between two departmental budgets.</summary>
public class TransferDraft
{
    public int Year { get; set; }
    public int SourceDepartmentId { get; set; }
    public int DestinationDepartmentId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Required, StringLength(500, MinimumLength = 5)]
    public string Reason { get; set; } = "";
}

/// <summary>A completed reallocation between departments in one fiscal year.</summary>
public record BudgetTransfer(int Id, int Year, string SourceDepartment, string DestinationDepartment,
    decimal Amount, string Reason, DateTimeOffset At);

/// <summary>One event in the request timeline, including the participant who performed it.</summary>
public record Entry(string Actor, Stage Status, DateTimeOffset At, string Comment = "");

/// <summary>A submitted request and its history. The ledger creates a new record when an action changes it.</summary>
public record Ticket(int Id, int BudgetId, string Department, string Owner, string Title,
    string Purpose, string Category, decimal Amount, DateTimeOffset Submitted,
    Stage Status, IReadOnlyList<Entry> History, DateTimeOffset? PaidAt = null, string? PaidBy = null)
{
    public string Reference => $"BR-{Id:D5}";
    public bool IsPaid => PaidAt.HasValue;
}

/// <summary>Financial totals for one budget or a group of budgets selected in the workspace.</summary>
public record Balance(decimal Allocated, decimal Actual, decimal Committed, decimal Pending)
{
    public decimal Available => Allocated - Actual - Committed;
    public decimal Utilization => Allocated == 0 ? 0 : Math.Round(100 * Actual / Allocated, 2);

    /// <summary>Combine monetary amounts first so utilization reflects the relative sizes of the selected budgets.</summary>
    public static Balance Sum(IEnumerable<Balance> rows) => new(
        rows.Sum(x => x.Allocated), rows.Sum(x => x.Actual),
        rows.Sum(x => x.Committed), rows.Sum(x => x.Pending));
}

/// <summary>One row in the departmental summary, keyed by budget ID.</summary>
public record Line(int Id, int DepartmentId, string Department, int Year, Balance Funds);
/// <summary>The snapshot returned to the portal for the selected participant.</summary>
public record Workspace(Viewer User, List<Line> Lines, List<Ticket> Tickets, List<Payment> Payments,
    List<BudgetTransfer> Transfers);
