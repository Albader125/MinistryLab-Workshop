using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Services;

public static class FinancialRules
{
    public static IEnumerable<Ticket> Commitments(IEnumerable<Ticket> requests) =>
        requests.Where(request => request.Status == Stage.Approved);

    public static Balance Calculate(Budget budget, IEnumerable<Ticket> requests, IEnumerable<Payment> payments)
    {
        var entries = requests.Where(r => r.BudgetId == budget.Id).ToList();
        var actual = payments.Where(p => p.BudgetId == budget.Id).Sum(p => p.Amount);
        var committed = Commitments(entries).Sum(r => r.Amount);
        var pending = entries.Where(r => r.Status == Stage.Pending).Sum(r => r.Amount);
        return new Balance(budget.Allocation, actual, committed, pending);
    }

    public static void Validate(Draft draft)
    {
        draft.Title = draft.Title.Trim();
        draft.Purpose = draft.Purpose.Trim();
        Validator.ValidateObject(draft, new ValidationContext(draft), true);
        if (!Draft.Categories.Contains(draft.Category) || decimal.Round(draft.Amount, 2) != draft.Amount)
            throw new ValidationException("Select a listed category and use at most two decimal places.");
    }

    public static void ValidateDecision(Ticket request, Stage outcome, string comment, decimal available)
    {
        if (request.Status != Stage.Pending)
            throw new ValidationException("This request has already been decided.");
        if (outcome is not (Stage.Approved or Stage.Rejected) || comment.Length > 600 ||
            outcome == Stage.Rejected && string.IsNullOrWhiteSpace(comment))
            throw new ValidationException("Enter a reason for rejection. Comments can contain up to 600 characters.");
        if (outcome == Stage.Approved && request.Amount > available)
            throw new ValidationException("Insufficient available budget. This request remains pending.");
    }
}
