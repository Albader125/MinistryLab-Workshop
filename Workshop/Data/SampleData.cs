using MinistryLab.Models;

namespace MinistryLab.Data;

public static class SampleData
{
    public static readonly Viewer Employee = new("Maya Nouri", 1, "Training Services", "Employee");
    public static readonly Viewer Approver = new("Sami Mansour", 1, "Training Services", "Approver");
    public static readonly Viewer Finance = new("Leila Rahim", 2, "Finance", "Finance");

    public static Viewer? ForRole(string role) => role switch
    {
        "Employee" => Employee,
        "Approver" => Approver,
        "Finance" => Finance,
        _ => null
    };

    internal static void Populate(WorkshopStore store)
    {
        string[] departments = ["Training Services", "Finance", "Information Technology",
            "Human Resources", "Administration", "Support Services"];
        string[] employees = [Employee.Name, "Nadia Saleh", "Omar Hadi", "Zara Karim", "Rami Faris", "Lina Noor"];
        string[] managers = [Approver.Name, "Ali Zaki", "Rana Amer", "Adam Hamad", "Marwa Salim", "Tariq Bashir"];
        decimal[] allocations = [100000, 280000, 460000, 180000, 220000, 160000];
        decimal[] spendingRates = [.65m, .42m, .58m, .37m, .71m, .49m];
        string[] items = ["Equipment rental", "Annual service plan", "Workshop logistics", "Office supplies", "Software renewal"];

        for (int i = 0; i < departments.Length; i++)
        {
            foreach (int year in new[] { 2026, 2025 })
            {
                var amount = allocations[i] - (year == 2025 ? 20000 : 0);
                var budget = new Budget(store.Budgets.Count + 1, i + 1, departments[i], year, amount);
                store.Budgets.Add(budget);
                var spent = amount * spendingRates[i];
                for (int j = 0; j < items.Length; j++)
                {
                    store.Payments.Add(new Payment(budget.Id, new DateOnly(year, 2 + 2 * j, 21 - i),
                        items[j], spent * (j + 2) / 20));
                }

                void Request(string title, decimal value, Stage status, int day, string owner, string comment, string category)
                {
                    var date = new DateTimeOffset(year, 11, day, 9 + i, 15, 0, TimeSpan.FromHours(3));
                    List<Entry> history = [new(owner, Stage.Pending, date)];
                    if (status != Stage.Pending)
                        history.Add(new(managers[i], status, date.AddDays(1), comment));
                    string purpose = $"Provide {title.ToLowerInvariant()} for the {budget.Department} team to deliver its quarterly service plan.";
                    store.Requests.Add(new Ticket(store.Requests.Count + 1, budget.Id, budget.Department, owner,
                        title, purpose, category, value, date, status, history));
                }

                Request("Team learning licenses", amount * .03m, Stage.Approved, 4, employees[i], "Included in the annual learning plan.", "Learning");
                Request("Meeting room display", amount * .02m, Stage.Approved, 12, employees[i], "Replacement equipment approved.", "Equipment");
                Request("Off-site planning day", 7200, Stage.Rejected, 17, employees[i], "Please use the available internal meeting rooms.", "Facilities");
                Request("Accessibility workshop", 4500 + i * 230, Stage.Pending, 23, employees[i], "", "Learning");
                Request("Portable projectors", 8100 + i * 410, Stage.Pending, 26, i == 0 ? "Dana Safi" : employees[i], "", "Equipment");
            }
        }
    }
}
