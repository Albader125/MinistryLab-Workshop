using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Data;
using MinistryLab.Models;

namespace MinistryLab.Services;

/// <summary>Persists workshop actions in MinistryLab and returns detached snapshots to the UI.</summary>
public sealed class EfLedger(IDbContextFactory<WorkshopDbContext> contextFactory) : ILedger
{
    public async Task<Workspace> Read(Viewer viewer)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var budgets = await db.Budgets.AsNoTracking()
            .Include(b => b.Department)
            .Where(b => viewer.Role == "Finance" || b.DepartmentId == viewer.DepartmentId)
            .OrderByDescending(b => b.FiscalYear).ThenBy(b => b.Department.Name)
            .ToListAsync();

        var budgetIds = budgets.Select(b => b.BudgetId).ToArray();
        var requests = await db.Requests.AsNoTracking()
            .Include(r => r.Budget).ThenInclude(b => b.Department)
            .Include(r => r.Owner)
            .Include(r => r.History).ThenInclude(h => h.Actor)
            .Where(r => budgetIds.Contains(r.BudgetId))
            .OrderByDescending(r => r.SubmittedAt)
            .ToListAsync();
        var visibleRequests = viewer.Role == "Employee"
            ? requests.Where(r => r.Owner.Name == viewer.Name).ToList()
            : requests;
        var payments = await db.Payments.AsNoTracking()
            .Where(p => budgetIds.Contains(p.BudgetId))
            .ToListAsync();

        var lines = budgets.Select(b =>
        {
            var budgetRequests = requests.Where(r => r.BudgetId == b.BudgetId).ToList();
            var actual = payments.Where(p => p.BudgetId == b.BudgetId).Sum(p => p.Amount);
            var committed = budgetRequests.Where(r => r.Status == nameof(Stage.Approved) && r.PaidAt is null).Sum(r => r.Amount);
            var pending = budgetRequests.Where(r => r.Status == nameof(Stage.Pending)).Sum(r => r.Amount);
            return new Line(b.BudgetId, b.DepartmentId, b.Department.Name, b.FiscalYear,
                new Balance(b.Allocation, actual, committed, pending));
        }).ToList();

        var tickets = visibleRequests.Select(ToTicket).ToList();
        var visiblePayments = viewer.Role == "Finance"
            ? payments.OrderByDescending(p => p.TransactionDate).ThenByDescending(p => p.RequestId)
                .Select(p => new Payment(p.BudgetId, p.TransactionDate, p.Description, p.Amount, p.RequestId)).ToList()
            : [];
        var transfers = viewer.Role == "Finance"
            ? await db.BudgetTransfers.AsNoTracking()
                .Include(t => t.SourceBudget).ThenInclude(b => b.Department)
                .Include(t => t.DestinationBudget).ThenInclude(b => b.Department)
                .OrderByDescending(t => t.OccurredAt)
                .Select(t => new BudgetTransfer(t.TransferId, t.FiscalYear,
                    t.SourceBudget.Department.Name, t.DestinationBudget.Department.Name,
                    t.Amount, t.Reason, t.OccurredAt))
                .ToListAsync()
            : [];

        return new Workspace(viewer, lines, tickets, visiblePayments, transfers);
    }

    public async Task<int> Submit(Viewer viewer, int budgetId, Draft draft)
    {
        FinancialRules.Validate(draft);
        await using var db = await contextFactory.CreateDbContextAsync();
        var budget = await db.Budgets.AsNoTracking().SingleOrDefaultAsync(b => b.BudgetId == budgetId);
        if (viewer.Role != "Employee" || budget?.DepartmentId != viewer.DepartmentId)
            throw new UnauthorizedAccessException();

        var owner = await db.People.SingleOrDefaultAsync(p => p.DepartmentId == viewer.DepartmentId &&
            p.Name == viewer.Name && p.Role == "Employee");
        if (owner is null) throw new UnauthorizedAccessException();

        var now = DateTimeOffset.UtcNow;
        var request = new RequestEntity
        {
            BudgetId = budgetId,
            OwnerPersonId = owner.PersonId,
            Title = draft.Title,
            Purpose = draft.Purpose,
            Category = draft.Category,
            Amount = draft.Amount,
            SubmittedAt = now,
            Status = nameof(Stage.Pending)
        };
        request.History.Add(new RequestHistoryEntity
        {
            ActorPersonId = owner.PersonId,
            Status = nameof(Stage.Pending),
            HappenedAt = now
        });
        db.Requests.Add(request);
        await db.SaveChangesAsync();
        return request.RequestId;
    }

    public async Task Decide(Viewer viewer, int id, Stage outcome, string comment)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var request = await LoadRequest(db, id);
        var budget = await db.Budgets.AsNoTracking().SingleAsync(b => b.BudgetId == request.BudgetId);
        if (viewer.Role != "Approver" || viewer.DepartmentId != budget.DepartmentId || viewer.Name == request.Owner.Name)
            throw new UnauthorizedAccessException();

        var available = await Available(db, request.BudgetId, budget.Allocation);
        FinancialRules.ValidateDecision(ToTicket(request), outcome, comment, available);
        var actor = await FindPerson(db, viewer, "Approver");
        request.Status = outcome.ToString();
        request.History.Add(new RequestHistoryEntity
        {
            ActorPersonId = actor.PersonId,
            Status = outcome.ToString(),
            HappenedAt = DateTimeOffset.UtcNow,
            Comment = comment.Trim()
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task Pay(Viewer viewer, int id)
    {
        if (viewer.Role != "Finance") throw new UnauthorizedAccessException();
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var request = await LoadRequest(db, id);
        if (request.Status != nameof(Stage.Approved))
            throw new ValidationException("Only approved requests can be paid.");
        if (request.PaidAt.HasValue)
            throw new ValidationException("This request has already been paid.");

        var payer = await FindPerson(db, viewer, "Finance");
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
        request.PaidAt = now;
        request.PaidByPersonId = payer.PersonId;
        db.Payments.Add(new PaymentEntity
        {
            BudgetId = request.BudgetId,
            TransactionDate = DateOnly.FromDateTime(now.DateTime),
            Description = request.Title,
            Amount = request.Amount,
            RequestId = request.RequestId
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task Transfer(Viewer viewer, TransferDraft transfer)
    {
        if (viewer.Role != "Finance") throw new UnauthorizedAccessException();
        transfer.Reason = transfer.Reason.Trim();
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var source = await db.Budgets.Include(b => b.Department).SingleOrDefaultAsync(b =>
            b.FiscalYear == transfer.Year && b.DepartmentId == transfer.SourceDepartmentId);
        var destination = await db.Budgets.Include(b => b.Department).SingleOrDefaultAsync(b =>
            b.FiscalYear == transfer.Year && b.DepartmentId == transfer.DestinationDepartmentId);
        if (source is null || destination is null)
            throw new ValidationException("Select departments with budgets in the chosen fiscal year.");

        FinancialRules.ValidateTransfer(transfer, await Available(db, source.BudgetId, source.Allocation));
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
        source.Allocation -= transfer.Amount;
        destination.Allocation += transfer.Amount;
        db.BudgetTransfers.Add(new BudgetTransferEntity
        {
            FiscalYear = source.FiscalYear,
            SourceBudgetId = source.BudgetId,
            DestinationBudgetId = destination.BudgetId,
            Amount = transfer.Amount,
            Reason = transfer.Reason,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<RequestEntity> LoadRequest(WorkshopDbContext db, int id)
    {
        var request = await db.Requests.Include(r => r.Budget).ThenInclude(b => b.Department)
            .Include(r => r.Owner)
            .Include(r => r.History).ThenInclude(h => h.Actor)
            .SingleOrDefaultAsync(r => r.RequestId == id);
        return request ?? throw new LedgerNotFoundException("Request not found.");
    }

    private static async Task<PersonEntity> FindPerson(WorkshopDbContext db, Viewer viewer, string role)
    {
        var person = await db.People.SingleOrDefaultAsync(p => p.Name == viewer.Name &&
            p.DepartmentId == viewer.DepartmentId && p.Role == role);
        return person ?? throw new UnauthorizedAccessException();
    }

    private static async Task<decimal> Available(WorkshopDbContext db, int budgetId, decimal allocation)
    {
        var spent = await db.Payments.Where(p => p.BudgetId == budgetId).SumAsync(p => (decimal?)p.Amount) ?? 0;
        var requests = await db.Requests.Where(r => r.BudgetId == budgetId).ToListAsync();
        var committed = requests.Where(r => r.Status == nameof(Stage.Approved) && r.PaidAt is null).Sum(r => r.Amount);
        return allocation - spent - committed;
    }

    private static Ticket ToTicket(RequestEntity request) => new(
        request.RequestId,
        request.BudgetId,
        request.Budget.Department.Name,
        request.Owner.Name,
        request.Title,
        request.Purpose,
        request.Category,
        request.Amount,
        request.SubmittedAt,
        Enum.Parse<Stage>(request.Status),
        request.History.OrderBy(h => h.HappenedAt)
            .Select(h => new Entry(h.Actor.Name, Enum.Parse<Stage>(h.Status), h.HappenedAt, h.Comment))
            .ToList(),
        request.PaidAt,
        request.PaidBy?.Name);
}
