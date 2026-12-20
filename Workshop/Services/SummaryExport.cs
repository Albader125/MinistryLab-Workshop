using MinistryLab.Data;
using MinistryLab.Models;
namespace MinistryLab.Services;

public static class SummaryExport
{
    public static async Task<IResult> Download(int year, int department, ILedger ledger)
    {
        var data = await ledger.Read(SampleData.Finance);
        var rows = data.Lines.Where(b => b.Year == year && (department == 0 || b.DepartmentId == department)).ToList();
        string Row(string name, Balance b) => FormattableString.Invariant(
            $"\"{name}\",{year},{b.Allocated:F2},{b.Actual:F2},{b.Committed:F2},{b.Available:F2},{b.Pending:F2},{b.Utilization}");
        var csv = "Department,Year,Allocated QAR,Actual QAR,Committed QAR,Available QAR,Pending QAR,Utilization %\r\n" +
            string.Join("\r\n", rows.Select(r => Row(r.Department, r.Funds))) + "\r\n" +
            Row("Total", Balance.Sum(rows.Select(r => r.Funds)));
        return Results.File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"Budget-{year}.csv");
    }
}
