using MinistryLab.Data;
using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Services;

public class InMemoryLedger(WorkshopStore store) : ILedger
{
    private Balance Funds(Budget budget) =>
        FinancialRules.Calculate(budget, store.Requests, store.Payments);

    public Task<Workspace> Read(Viewer viewer)
    {
        lock (store.Gate)
        {
            var lines = store.Budgets
                .Where(b => viewer.Role == "Finance" || b.DepartmentId == viewer.DepartmentId)
                .OrderByDescending(b => b.Year).ThenBy(b => b.Department)
                .Select(b => new Line(b.Id, b.DepartmentId, b.Department, b.Year, Funds(b)))
                .ToList();

            var requests = store.Requests
                .Where(r => lines.Any(b => b.Id == r.BudgetId))
                .Where(r => viewer.Role != "Employee" || r.Owner == viewer.Name)
                .OrderByDescending(r => r.Submitted).ToList();

            var payments = viewer.Role == "Finance"
                ? store.Payments.OrderByDescending(p => p.Date).ThenByDescending(p => p.RequisitionId).ToList()
                : [];

            return Task.FromResult(new Workspace(viewer, lines, requests, payments));
        }
    }

    public Task<int> Submit(Viewer viewer, int budgetId, Draft draft)
    {
        lock (store.Gate)
        {
            var budget = store.Budgets.Find(b => b.Id == budgetId);
            if (viewer.Role != "Employee" || budget?.DepartmentId != viewer.DepartmentId)
                throw new UnauthorizedAccessException();

            FinancialRules.Validate(draft);
            int id = store.Requests.Count + 1;
            var now = DateTimeOffset.UtcNow;
            store.Requests.Add(new Ticket(id, budgetId, budget.Department, viewer.Name, draft.Title,
                draft.Purpose, draft.Category, draft.Amount, now, Stage.Pending,
                [new Entry(viewer.Name, Stage.Pending, now)]));
            return Task.FromResult(id);
        }
    }

    private int FindRequest(int id)
    {
        var index = store.Requests.FindIndex(r => r.Id == id);
        return index >= 0 ? index : throw new ValidationException("Request not found.");
    }

    public Task Decide(Viewer viewer, int id, Stage outcome, string comment)
    {
        lock (store.Gate)
        {
            int index = FindRequest(id);
            var request = store.Requests[index];
            var budget = store.Budgets.Single(b => b.Id == request.BudgetId);
            if (viewer.Role != "Approver" || viewer.DepartmentId != budget.DepartmentId || viewer.Name == request.Owner)
                throw new UnauthorizedAccessException();

            FinancialRules.ValidateDecision(request, outcome, comment, Funds(budget).Available);
            var decision = new Entry(viewer.Name, outcome, DateTimeOffset.UtcNow, comment.Trim());
            store.Requests[index] = request with { Status = outcome, History = [.. request.History, decision] };
            return Task.CompletedTask;
        }
    }

    public Task Pay(Viewer viewer, int id)
    {
        lock (store.Gate)
        {
            if (viewer.Role != "Finance") throw new UnauthorizedAccessException();
            int index = FindRequest(id);
            var request = store.Requests[index];
            if (request.Status != Stage.Approved)
                throw new ValidationException("Only approved requests can be paid.");
            if (request.IsPaid)
                throw new ValidationException("This request has already been paid.");

            var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
            store.Payments.Add(new Payment(request.BudgetId, DateOnly.FromDateTime(now.DateTime),
                request.Title, request.Amount, id));
            store.Requests[index] = request with { PaidAt = now, PaidBy = viewer.Name };
            return Task.CompletedTask;
        }
    }
}
