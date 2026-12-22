using System.ComponentModel.DataAnnotations;
using MinistryLab.Models;

namespace MinistryLab.Services;

public sealed class LedgerNotFoundException(string message) : ValidationException(message);

/// <summary>The portal and CSV endpoint use this contract. Task results also allow an implementation that reads data asynchronously.</summary>
public interface ILedger
{
    /// <summary>Load the records visible in the selected role.</summary>
    Task<Workspace> Read(Viewer viewer);
    /// <summary>Validate the draft and return the new request ID for the details view.</summary>
    Task<int> Submit(Viewer viewer, int budgetId, Draft draft);
    /// <summary>Review a pending request using the current budget and the selected approver.</summary>
    Task Decide(Viewer viewer, int id, Stage outcome, string comment);
    /// <summary>Record a full payment for a request selected by the finance officer.</summary>
    Task Pay(Viewer viewer, int id);
    /// <summary>Move allocation between two departmental budgets in the same fiscal year.</summary>
    Task Transfer(Viewer viewer, TransferDraft transfer);
}
