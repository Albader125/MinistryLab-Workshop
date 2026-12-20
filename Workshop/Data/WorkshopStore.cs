using MinistryLab.Models;

namespace MinistryLab.Data;

public class WorkshopStore
{
    internal object Gate { get; } = new();
    internal List<Budget> Budgets { get; } = [];
    internal List<Ticket> Requests { get; } = [];
    internal List<Payment> Payments { get; } = [];

    public WorkshopStore() => SampleData.Populate(this);
}
