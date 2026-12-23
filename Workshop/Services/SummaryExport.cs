using MinistryLab.Models;
namespace MinistryLab.Services;

/// <summary>Creates a downloadable CSV using the same ledger data as the financial workspace.</summary>
public static class SummaryExport
{
    /// <summary>Read the year and department from the download URL. Department zero includes all departments.</summary>
    public static async Task<IResult> Download(int year, int department, HttpContext context,
        CurrentParticipant current, ILedger ledger)
    {
        var viewer = await current.Resolve(context.User);
        if (viewer is null || viewer.Role != "Finance") return Results.Forbid();
        var data = await ledger.Read(viewer);
        var rows = data.Lines.Where(b => b.Year == year && (department == 0 || b.DepartmentId == department)).ToList();
        // Use invariant numeric formatting so decimal separators do not depend on the computer language.
        string Row(string name, Balance b) => FormattableString.Invariant(
            $"\"{name}\",{year},{b.Allocated:F2},{b.Actual:F2},{b.Committed:F2},{b.Available:F2},{b.Pending:F2},{b.Utilization}");
        var csv = "Department,Year,Allocated QAR,Actual QAR,Committed QAR,Available QAR,Pending QAR,Utilization %\r\n" +
            string.Join("\r\n", rows.Select(r => Row(r.Department, r.Funds))) + "\r\n" +
            Row("Total", Balance.Sum(rows.Select(r => r.Funds)));
        return Results.File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"Budget-{year}.csv");
    }
}
