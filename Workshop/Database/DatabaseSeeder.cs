using System.Data;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Data;

namespace MinistryLab.Database;

/// <summary>Installs the deterministic classroom records when MinistryLab has no department data.</summary>
public static class DatabaseSeeder
{
    // Retrying the whole transaction is safe: it does nothing once departments exist.
    public static Task SeedAsync(WorkshopDbContext db) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(() =>
        {
            db.ChangeTracker.Clear();
            return InsertSampleData(db);
        });

    private static async Task InsertSampleData(WorkshopDbContext db)
    {
        if (await db.Departments.AnyAsync()) return;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Departments.AnyAsync())
        {
            await transaction.RollbackAsync();
            return;
        }

        string[] departments = ["Training Services", "Finance", "Information Technology",
            "Human Resources", "Administration", "Support Services"];
        string[] employees = ["Maya Nouri", "Nadia Saleh", "Omar Hadi", "Zara Karim", "Rami Faris", "Lina Noor"];
        string[] managers = ["Sami Mansour", "Ali Zaki", "Rana Amer", "Adam Hamad", "Marwa Salim", "Tariq Bashir"];
        decimal[] allocations = [100000, 280000, 460000, 180000, 220000, 160000];
        decimal[] spendingRates = [.65m, .42m, .58m, .37m, .71m, .49m];
        string[] items = ["Equipment rental", "Annual service plan", "Workshop logistics", "Office supplies", "Software renewal"];

        var departmentRows = departments.Select(name => new DepartmentEntity { Name = name }).ToList();
        db.Departments.AddRange(departmentRows);
        await db.SaveChangesAsync();

        var people = new Dictionary<(int DepartmentId, string Name, string Role), PersonEntity>();
        void AddPerson(int departmentId, string name, string role)
        {
            var key = (departmentId, name, role);
            if (!people.ContainsKey(key))
            {
                var person = new PersonEntity
                {
                    DepartmentId = departmentId,
                    Name = name,
                    Role = role
                };
                people.Add(key, person);
                db.People.Add(person);
            }
        }

        for (int i = 0; i < departments.Length; i++)
        {
            int departmentId = departmentRows[i].DepartmentId;
            AddPerson(departmentId, employees[i], "Employee");
            AddPerson(departmentId, managers[i], "Approver");
        }
        AddPerson(2, "Leila Rahim", "Finance");
        AddPerson(1, "Dana Safi", "Employee");
        await db.SaveChangesAsync();

        var budgets = new Dictionary<(int DepartmentId, int Year), BudgetEntity>();
        for (int i = 0; i < departments.Length; i++)
        {
            foreach (int year in new[] { 2026, 2025 })
            {
                decimal allocation = allocations[i] - (year == 2025 ? 20000 : 0);
                var budget = new BudgetEntity
                {
                    DepartmentId = departmentRows[i].DepartmentId,
                    FiscalYear = (short)year,
                    Allocation = allocation
                };
                budgets.Add((departmentRows[i].DepartmentId, year), budget);
                db.Budgets.Add(budget);
            }
        }
        await db.SaveChangesAsync();

        for (int i = 0; i < departments.Length; i++)
        {
            int departmentId = departmentRows[i].DepartmentId;
            foreach (int year in new[] { 2026, 2025 })
            {
                var budget = budgets[(departmentId, year)];
                decimal allocation = budget.Allocation;
                decimal spent = allocation * spendingRates[i];
                for (int j = 0; j < items.Length; j++)
                {
                    db.Payments.Add(new PaymentEntity
                    {
                        BudgetId = budget.BudgetId,
                        TransactionDate = new DateOnly(year, 2 + 2 * j, 21 - i),
                        Description = items[j],
                        Amount = spent * (j + 2) / 20
                    });
                }

                void AddRequest(string title, decimal amount, string status, int day, string ownerName,
                    string comment, string category)
                {
                    var submitted = new DateTimeOffset(year, 11, day, 9 + i, 15, 0, TimeSpan.FromHours(3));
                    var owner = people[(departmentId, ownerName, "Employee")];
                    var request = new RequestEntity
                    {
                        BudgetId = budget.BudgetId,
                        OwnerPersonId = owner.PersonId,
                        Title = title,
                        Purpose = $"Provide {title.ToLowerInvariant()} for the {departments[i]} team to deliver its quarterly service plan.",
                        Category = category,
                        Amount = amount,
                        SubmittedAt = submitted,
                        Status = status
                    };
                    request.History.Add(new RequestHistoryEntity
                    {
                        ActorPersonId = owner.PersonId,
                        Status = "Pending",
                        HappenedAt = submitted
                    });
                    if (status != "Pending")
                    {
                        var manager = people[(departmentId, managers[i], "Approver")];
                        request.History.Add(new RequestHistoryEntity
                        {
                            ActorPersonId = manager.PersonId,
                            Status = status,
                            HappenedAt = submitted.AddDays(1),
                            Comment = comment
                        });
                    }
                    db.Requests.Add(request);
                }

                AddRequest("Team learning licenses", allocation * .03m, "Approved", 4, employees[i], "Included in the annual learning plan.", "Learning");
                AddRequest("Meeting room display", allocation * .02m, "Approved", 12, employees[i], "Replacement equipment approved.", "Equipment");
                AddRequest("Off-site planning day", 7200, "Rejected", 17, employees[i], "Please use the available internal meeting rooms.", "Facilities");
                AddRequest("Accessibility workshop", 4500 + i * 230, "Pending", 23, employees[i], "", "Learning");
                AddRequest("Portable projectors", 8100 + i * 410, "Pending", 26, i == 0 ? "Dana Safi" : employees[i], "", "Equipment");
            }
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
