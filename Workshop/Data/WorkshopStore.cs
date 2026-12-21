using MinistryLab.Models;

namespace MinistryLab.Data;

/// <summary>Owns the shared classroom data. Starting a new process creates a fresh set of sample records.</summary>
public class WorkshopStore
{
    // All ledger operations lock this same object so different tabs cannot interleave updates.
    internal object Gate { get; } = new();
    internal List<Budget> Budgets { get; } = [];
    internal List<Ticket> Requests { get; } = [];
    internal List<Payment> Payments { get; } = [];
    internal List<BudgetTransfer> Transfers { get; } = [];

    /// <summary>Populate once when dependency injection first creates the singleton.</summary>
    public WorkshopStore() => SampleData.Populate(this);
}
