using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Models;

public record Viewer(string Name, int DepartmentId, string Department, string Role);

public record Budget(int Id, int DepartmentId, string Department, int Year, decimal Allocation);
public record Payment(int BudgetId, DateOnly Date, string Description, decimal Amount, int? RequisitionId = null);

public enum Stage { Pending, Approved, Rejected }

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

public record Entry(string Actor, Stage Status, DateTimeOffset At, string Comment = "");

public record Ticket(int Id, int BudgetId, string Department, string Owner, string Title,
    string Purpose, string Category, decimal Amount, DateTimeOffset Submitted,
    Stage Status, IReadOnlyList<Entry> History, DateTimeOffset? PaidAt = null, string? PaidBy = null)
{
    public string Reference => $"BR-{Id:D5}";
    public bool IsPaid => PaidAt.HasValue;
}

public record Balance(decimal Allocated, decimal Actual, decimal Committed, decimal Pending)
{
    public decimal Available => Allocated - Actual - Committed;
    public decimal Utilization => Allocated == 0 ? 0 : Math.Round(100 * Actual / Allocated, 2);

    public static Balance Sum(IEnumerable<Balance> rows) => new(
        rows.Sum(x => x.Allocated), rows.Sum(x => x.Actual),
        rows.Sum(x => x.Committed), rows.Sum(x => x.Pending));
}

public record Line(int Id, int DepartmentId, string Department, int Year, Balance Funds);
public record Workspace(Viewer User, List<Line> Lines, List<Ticket> Tickets, List<Payment> Payments);
