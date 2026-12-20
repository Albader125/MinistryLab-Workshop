using MinistryLab.Models;

namespace MinistryLab.Services;

public interface ILedger
{
    Task<Workspace> Read(Viewer viewer);
    Task<int> Submit(Viewer viewer, int budgetId, Draft draft);
    Task Decide(Viewer viewer, int id, Stage outcome, string comment);
    Task Pay(Viewer viewer, int id);
}
