using MinistryLab.Data;
using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Services;

/// <summary>Implements the workshop workflow against shared lists. Operations complete synchronously while the store is locked.</summary>
public class InMemoryLedger(WorkshopStore store) : ILedger
{
    private Balance Funds(Budget budget) =>
        FinancialRules.Calculate(budget, store.Requests, store.Payments);

    /// <summary>Build a snapshot so components can render lists after the lock has been released.</summary>
    public Task<Workspace> Read(Viewer viewer)
    {
        lock (store.Gate)
        {
            // Start with the budgets visible to this participant. The portal chooses the first year as its default.
            var lines = store.Budgets
                .Where(b => viewer.Role == "Finance" || b.DepartmentId == viewer.DepartmentId)
                .OrderByDescending(b => b.Year).ThenBy(b => b.Department)
                .Select(b => new Line(b.Id, b.DepartmentId, b.Department, b.Year, Funds(b)))
                .ToList();

            // Employees see their own submissions. Approvers see requests across their assigned department.
            var requests = store.Requests
                .Where(r => lines.Any(b => b.Id == r.BudgetId))
                .Where(r => viewer.Role != "Employee" || r.Owner == viewer.Name)
                .OrderByDescending(r => r.Submitted).ToList();

            var payments = viewer.Role == "Finance"
                ? store.Payments.OrderByDescending(p => p.Date).ThenByDescending(p => p.RequisitionId).ToList()
                : [];
            var transfers = viewer.Role == "Finance"
                ? store.Transfers.OrderByDescending(t => t.At).ToList()
                : [];

            return Task.FromResult(new Workspace(viewer, lines, requests, payments, transfers));
        }
    }

    /// <summary>Create a request using the participant and budget supplied by the workspace.</summary>
    public Task<int> Submit(Viewer viewer, int budgetId, Draft draft)
    {
        lock (store.Gate)
        {
            var budget = store.Budgets.Find(b => b.Id == budgetId);
            if (viewer.Role != "Employee" || budget?.DepartmentId != viewer.DepartmentId)
                throw new UnauthorizedAccessException();

            FinancialRules.Validate(draft);
            // The workshop only appends requests, so the next position provides a unique ID during this run.
            int id = store.Requests.Count + 1;
            var now = DateTimeOffset.UtcNow;
            store.Requests.Add(new Ticket(id, budgetId, budget.Department, viewer.Name, draft.Title,
                draft.Purpose, draft.Category, draft.Amount, now, Stage.Pending,
                [new Entry(viewer.Name, Stage.Pending, now)]));
            return Task.FromResult(id);
        }
    }

    // Translate the public request ID into a list position before replacing a record.
    private int FindRequest(int id)
    {
        var index = store.Requests.FindIndex(r => r.Id == id);
        return index >= 0 ? index : throw new ValidationException("Request not found.");
    }

    /// <summary>Check the role, budget and latest request state together before recording the decision.</summary>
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
            // The record copy retains the original fields and appends an entry to a new history collection.
            store.Requests[index] = request with { Status = outcome, History = [.. request.History, decision] };
            return Task.CompletedTask;
        }
    }

    /// <summary>Record the transaction and its audit details together so other tabs see a consistent snapshot.</summary>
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

            // Use Qatar local time to select the transaction date, including near midnight UTC.
            var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
            store.Payments.Add(new Payment(request.BudgetId, DateOnly.FromDateTime(now.DateTime),
                request.Title, request.Amount, id));
            store.Requests[index] = request with { PaidAt = now, PaidBy = viewer.Name };
            return Task.CompletedTask;
        }
    }

    /// <summary>Validate and apply both sides of a transfer while holding the shared store lock.</summary>
    public Task Transfer(Viewer viewer, TransferDraft transfer)
    {
        lock (store.Gate)
        {
            if (viewer.Role != "Finance") throw new UnauthorizedAccessException();

            int sourceIndex = store.Budgets.FindIndex(b =>
                b.Year == transfer.Year && b.DepartmentId == transfer.SourceDepartmentId);
            int destinationIndex = store.Budgets.FindIndex(b =>
                b.Year == transfer.Year && b.DepartmentId == transfer.DestinationDepartmentId);
            if (sourceIndex < 0 || destinationIndex < 0)
                throw new ValidationException("Select departments with budgets in the chosen fiscal year.");

            var source = store.Budgets[sourceIndex];
            var destination = store.Budgets[destinationIndex];
            FinancialRules.ValidateTransfer(transfer, Funds(source).Available);

            var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
            store.Budgets[sourceIndex] = source with { Allocation = source.Allocation - transfer.Amount };
            store.Budgets[destinationIndex] = destination with { Allocation = destination.Allocation + transfer.Amount };
            store.Transfers.Add(new BudgetTransfer(store.Transfers.Count + 1, transfer.Year,
                source.Department, destination.Department, transfer.Amount, transfer.Reason, now));
            return Task.CompletedTask;
        }
    }
}
