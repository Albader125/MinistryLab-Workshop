using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using MinistryLab.Data;
using MinistryLab.Services;
using MinistryLab.Models;
using System.ComponentModel.DataAnnotations;

namespace MinistryLab.Components.Pages;

/// <summary>The other half of Portal.razor. This class coordinates navigation, form state and ledger calls for one interactive session.</summary>
public partial class Portal
{
    // Keep the current screen and form values while updating both translated labels and document direction.
    async Task SwitchLanguage()
    {
        Arabic = !Arabic;
        await JS.InvokeVoidAsync("setArabic", Arabic, false);
    }
    // The first render shows a loading message until the ledger returns a workspace.
    Workspace? data;
    // The path role is checked against the signed-in person's role before workspace data is loaded.
    [Parameter] public string Role { get; set; } = "";
    [Inject] AuthenticationStateProvider AuthenticationStateProvider { get; set; } = null!;
    [Inject] CurrentParticipant CurrentParticipant { get; set; } = null!;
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
    TransferDraft transferDraft = new();
    string Heading => tab != "Dashboard" ? tab : Employee ? (Arabic ? "مرحبًا، " : "Welcome, ") + User.Name.Split(' ')[0] : Approver ? "Approval dashboard" : "Financial dashboard";
    // The sidebar enumerates these links. Each tuple pairs a navigation label with an icon name.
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
                yield return ("Budget transfers", "right-left");
            }
        }
    }
    // Apply the header filters once here. The ticket and payment lists below follow the same budget IDs.
    List<Line> Lines => data!.Lines.Where(b => b.Year == year && (department == 0 || b.DepartmentId == department)).ToList();
    Line BudgetFor(int key) => data!.Lines.Single(b => b.Id == key);
    Balance Funds => Balance.Sum(Lines.Select(b => b.Funds));
    List<Ticket> Tickets => data!.Tickets.Where(t => Lines.Any(b => b.Id == t.BudgetId)).ToList();
    List<Payment> Payments => data!.Payments.Where(t => Lines.Any(b => b.Id == t.BudgetId)).ToList();
    List<Line> TransferDepartments => data!.Lines.Where(b => b.Year == transferDraft.Year)
        .DistinctBy(b => b.DepartmentId).OrderBy(b => b.Department).ToList();
    Line? TransferSource => TransferDepartments.FirstOrDefault(b => b.DepartmentId == transferDraft.SourceDepartmentId);
    List<BudgetTransfer> TransfersForYear => data!.Transfers.Where(t => t.Year == transferDraft.Year).ToList();
    string TransferDepartment(int departmentId) =>
        TransferDepartments.FirstOrDefault(b => b.DepartmentId == departmentId)?.Department ?? "";
    Ticket? Selected => data!.Tickets.Find(t => t.Id == id);
    // Restore the browser language and resolve the authenticated staff member before loading the dashboard.
    protected override async Task OnInitializedAsync()
    {
        Arabic = await JS.InvokeAsync<bool>("isArabic");
        var authentication = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var viewer = await CurrentParticipant.Resolve(authentication.User);
        if (viewer is null)
        {
            Navigation.NavigateTo("/admin", forceLoad: true);
            return;
        }
        if (!string.Equals(Role, viewer.Role, StringComparison.Ordinal))
        {
            Navigation.NavigateTo($"/workspace/{viewer.Role}", forceLoad: true);
            return;
        }
        participant = viewer;
        await Refresh();
        year = data!.Lines.First().Year;
        transferDraft.Year = year;
    }
    // Read a fresh snapshot, including actions completed in other tabs.
    async Task Refresh()
    {
        data = await Ledger.Read(participant);
        message = error = "";
    }
    // Change the active view in the current component and clear inputs that belong to the previous action.
    async Task Go(string name)
    {
        open = false;
        tab = name;
        comment = "";
        if (name == "New request") draft = new();
        if (name == "Budget transfers") transferDraft.Year = year;
        await Refresh();
        await JS.InvokeVoidAsync("scrollTo", 0, 0);
    }
    // Remember the originating view so Back can return to the same workspace section.
    async Task Details(int key) { previous = tab; id = key; await Go("Details"); }
    Task Back() => Go(previous);
    void ReviewPayment(int key)
    {
        if (!Finance || busy) return;
        id = key;
        message = "";
        Confirm("Payment");
    }
    // Stage the action for review. The ledger is called only when the user accepts the dialog.
    void Confirm(string action)
    {
        error = "";
        if (action == "Reject" && string.IsNullOrWhiteSpace(comment)) { error = "Enter a reason for rejection."; return; }
        confirm = action; show = true;
    }
    // The dialog element is available to JavaScript only after Blazor renders it.
    protected override async Task OnAfterRenderAsync(bool first)
    {
        if (show) { show = false; await JS.InvokeVoidAsync("showReview", dialog); }
    }
    // Dispatch the confirmed action and reload the workspace before showing its result.
    async Task Commit()
    {
        // Ignore repeated clicks while this component is waiting for the current operation.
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
            else if (confirm == "Transfer")
            {
                await Ledger.Transfer(participant, transferDraft);
                transferDraft = new TransferDraft { Year = transferDraft.Year };
            }
            else await Ledger.Decide(participant, id, confirm == "Approve" ? Stage.Approved : Stage.Rejected, comment);
            await Refresh();
            message = confirm switch
            {
                "Payment" => "Payment recorded.",
                "Submit" => "Submitted for approval.",
                "Transfer" => "Budget transfer completed.",
                _ => Selected!.Status.ToString()
            };
            comment = "";
        }
        catch (ValidationException e) { await Refresh(); error = e.Message; }
        catch (UnauthorizedAccessException) { error = "You do not have permission for this action."; }
        finally { busy = false; confirm = ""; }
    }
}


