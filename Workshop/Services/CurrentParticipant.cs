using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Data;
using MinistryLab.Models;

namespace MinistryLab.Services;

public sealed class CurrentParticipant(
    UserManager<ApplicationUser> users,
    IDbContextFactory<WorkshopDbContext> contextFactory)
{
    public async Task<Viewer?> Resolve(ClaimsPrincipal principal)
    {
        var user = await users.GetUserAsync(principal);
        if (user?.PersonId is not int personId) return null;

        await using var db = await contextFactory.CreateDbContextAsync();
        var person = await db.People.AsNoTracking().Include(p => p.Department)
            .SingleOrDefaultAsync(p => p.PersonId == personId);
        if (person is null || person.Role is not ("Employee" or "Approver" or "Finance")) return null;
        if (!await users.IsInRoleAsync(user, person.Role)) return null;

        return new Viewer(person.Name, person.DepartmentId, person.Department.Name, person.Role);
    }
}
