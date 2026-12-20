using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MinistryLab.Data;
using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Components.Pages;

public partial class Portal
{
    async Task SwitchLanguage()
    {
        Arabic = !Arabic;
        await JS.InvokeVoidAsync("setArabic", Arabic, false);
    }
    Workspace? data;
    [Parameter] public string Role { get; set; } = "";
    Viewer participant = null!;
    Viewer User => data!.User;
    bool Employee => User.Role == "Employee";
    bool Approver => User.Role == "Approver";
    bool Finance => User.Role == "Finance";
    bool open, busy, show;
    int year, department, id;
    string tab = "Dashboard", previous = "Dashboard", message = "", error = "", comment = "", confirm = "";
    ElementReference dialog;
    Draft draft = new();
    string Heading => tab != "Dashboard" ? tab : Employee ? (Arabic ? "مرحبًا، " : "Welcome, ") + User.Name.Split(' ')[0] : Approver ? "Approval dashboard" : "Financial dashboard";
    IEnumerable<(string Name, string Icon)> Links
    {
        get
        {
            yield return ("Dashboard", "table-cells-large");
            yield return (Approver ? "Approvals" : "Requests", "file-lines");
            if (Employee) yield return ("New request", "square-plus");
            if (Finance)
            {
                yield return ("Expenditures", "receipt");
                yield return ("Reports", "chart-column");
            }
        }
    }
    List<Line> Lines => data!.Lines.Where(b => b.Year == year && (department == 0 || b.DepartmentId == department)).ToList();
    Line BudgetFor(int key) => data!.Lines.Single(b => b.Id == key);
    Balance Funds => Balance.Sum(Lines.Select(b => b.Funds));
    List<Ticket> Tickets => data!.Tickets.Where(t => Lines.Any(b => b.Id == t.BudgetId)).ToList();
    List<Payment> Payments => data!.Payments.Where(t => Lines.Any(b => b.Id == t.BudgetId)).ToList();
    Ticket? Selected => data!.Tickets.Find(t => t.Id == id);
    protected override async Task OnInitializedAsync()
    {
        Arabic = await JS.InvokeAsync<bool>("isArabic");
        if (SampleData.ForRole(Role) is not { } viewer)
        {
            Navigation.NavigateTo("/", forceLoad: true);
            return;
        }
        participant = viewer;
        await Refresh();
        year = data!.Lines.First().Year;
    }
    async Task Refresh()
    {
        data = await Ledger.Read(participant);
        message = error = "";
    }
    async Task Go(string name)
    {
        open = false;
        tab = name;
        comment = "";
        if (name == "New request") draft = new();
        await Refresh();
        await JS.InvokeVoidAsync("scrollTo", 0, 0);
    }
    async Task Details(int key) { previous = tab; id = key; await Go("Details"); }
    Task Back() => Go(previous);
    void ReviewPayment(int key)
    {
        if (!Finance || busy) return;
        id = key;
        message = "";
        Confirm("Payment");
    }
    void Confirm(string action)
    {
        error = "";
        if (action == "Reject" && string.IsNullOrWhiteSpace(comment)) { error = "Enter a reason for rejection."; return; }
        confirm = action; show = true;
    }
    protected override async Task OnAfterRenderAsync(bool first)
    {
        if (show) { show = false; await JS.InvokeVoidAsync("showReview", dialog); }
    }
    async Task Commit()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (confirm == "Submit")
            {
                id = await Ledger.Submit(participant, Lines.Single().Id, draft);
                previous = "Requests";
                tab = "Details";
                draft = new();
            }
            else if (confirm == "Payment")
            {
                await Ledger.Pay(participant, id);
            }
            else await Ledger.Decide(participant, id, confirm == "Approve" ? Stage.Approved : Stage.Rejected, comment);
            await Refresh();
            message = confirm == "Payment" ? "Payment recorded." : (confirm == "Submit" ? "Submitted for approval." : Selected!.Status.ToString());
            comment = "";
        }
        catch (ValidationException e) { await Refresh(); error = e.Message; }
        catch (UnauthorizedAccessException) { error = "You do not have permission for this action."; }
        finally { busy = false; confirm = ""; }
    }
}


