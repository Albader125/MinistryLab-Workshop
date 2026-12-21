using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Services;

/// <summary>Shared calculations and validation used by the workshop workflow. These methods have no UI or storage dependencies.</summary>
public static class FinancialRules
{
    public static IEnumerable<Ticket> Commitments(IEnumerable<Ticket> requests) =>
        requests.Where(request => request.Status == Stage.Approved && !request.IsPaid);

    /// <summary>Build a summary for a single budget ID from the supplied records.</summary>
    public static Balance Calculate(Budget budget, IEnumerable<Ticket> requests, IEnumerable<Payment> payments)
    {
        var entries = requests.Where(r => r.BudgetId == budget.Id).ToList();
        var actual = payments.Where(p => p.BudgetId == budget.Id).Sum(p => p.Amount);
        var committed = Commitments(entries).Sum(r => r.Amount);
        var pending = entries.Where(r => r.Status == Stage.Pending).Sum(r => r.Amount);
        return new Balance(budget.Allocation, actual, committed, pending);
    }

    /// <summary>Normalize user input before applying model annotations and additional category and currency checks.</summary>
    public static void Validate(Draft draft)
    {
        draft.Title = draft.Title.Trim();
        draft.Purpose = draft.Purpose.Trim();
        Validator.ValidateObject(draft, new ValidationContext(draft), true);
        if (!Draft.Categories.Contains(draft.Category) || decimal.Round(draft.Amount, 2) != draft.Amount)
            throw new ValidationException("Select a listed category and use at most two decimal places.");
    }

    /// <summary>Validate the decision against the latest request state and report failures to the caller as validation errors.</summary>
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

    /// <summary>Normalize and validate a reallocation against the source budget's current available balance.</summary>
    public static void ValidateTransfer(TransferDraft transfer, decimal sourceAvailable)
    {
        transfer.Reason = transfer.Reason.Trim();
        Validator.ValidateObject(transfer, new ValidationContext(transfer), true);
        if (transfer.SourceDepartmentId == transfer.DestinationDepartmentId)
            throw new ValidationException("Choose two different departments for the transfer.");
        if (decimal.Round(transfer.Amount, 2) != transfer.Amount)
            throw new ValidationException("Use no more than two decimal places for the transfer amount.");
        if (transfer.Amount > sourceAvailable)
            throw new ValidationException("Transfer amount exceeds the source department's available balance.");
    }
}
