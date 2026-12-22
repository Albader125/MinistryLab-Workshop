using MinistryLab.Models;

namespace MinistryLab.Data;

/// <summary>Defines the selectable classroom participants used by the role selector.</summary>
public static class SampleData
{
    public static readonly Viewer Employee = new("Maya Nouri", 1, "Training Services", "Employee");
    public static readonly Viewer Approver = new("Sami Mansour", 1, "Training Services", "Approver");
    public static readonly Viewer Finance = new("Leila Rahim", 2, "Finance", "Finance");

    /// <summary>Map a role from the workspace URL to a known participant. Unknown roles return null.</summary>
    public static Viewer? ForRole(string role) => role switch
    {
        "Employee" => Employee,
        "Approver" => Approver,
        "Finance" => Finance,
        _ => null
    };
}
