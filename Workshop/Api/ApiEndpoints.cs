using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MinistryLab.Data;
using MinistryLab.Models;
using MinistryLab.Services;

namespace MinistryLab.Api;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapWorkshopApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/participants", () => Results.Ok(
            new[] { SampleData.Employee, SampleData.Approver, SampleData.Finance }
                .Select(viewer => new ParticipantResponse(viewer.Role, viewer.Name, viewer.DepartmentId, viewer.Department))));

        var api = endpoints.MapGroup("/api/v1/{role}");

        api.MapGet("/workspace", async (string role, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            return await Execute(async () => Results.Ok(await ledger.Read(viewer)));
        });

        api.MapGet("/requests", async (string role, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            return await Execute(async () => Results.Ok((await ledger.Read(viewer)).Tickets));
        });

        api.MapGet("/requests/{id:int}", async (string role, int id, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            return await Execute(async () =>
            {
                var ticket = (await ledger.Read(viewer)).Tickets.FirstOrDefault(request => request.Id == id);
                if (ticket is null) return Results.NotFound();
                return Results.Ok(ticket);
            });
        }).WithName("GetWorkshopRequest");

        api.MapPost("/requests", async (string role, [FromBody] SubmitRequest? request, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            if (request?.Draft is null) return Results.Problem("A request draft is required.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                var id = await ledger.Submit(viewer, request.BudgetId, request.Draft);
                return Results.CreatedAtRoute("GetWorkshopRequest", new { role, id },
                    new { id, reference = $"BR-{id:D5}" });
            });
        });

        api.MapPost("/requests/{id:int}/decisions", async (
            string role, int id, [FromBody] DecisionRequest? decision, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            if (decision is null || !Enum.TryParse<Stage>(decision.Outcome, true, out var outcome))
                return Results.Problem("Outcome must be Approved or Rejected.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                await ledger.Decide(viewer, id, outcome, decision.Comment ?? "");
                return Results.NoContent();
            });
        });

        api.MapPost("/requests/{id:int}/payment", async (string role, int id, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            return await Execute(async () =>
            {
                await ledger.Pay(viewer, id);
                return Results.NoContent();
            });
        });

        api.MapPost("/budget-transfers", async (
            string role, [FromBody] TransferDraft? transfer, ILedger ledger) =>
        {
            if (SampleData.ForRole(role) is not { } viewer) return Results.NotFound();
            if (transfer is null) return Results.Problem("A transfer draft is required.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                await ledger.Transfer(viewer, transfer);
                return Results.NoContent();
            });
        });

        return endpoints;
    }

    private static async Task<IResult> Execute(Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (LedgerNotFoundException exception)
        {
            return Results.Problem(exception.Message, statusCode: StatusCodes.Status404NotFound);
        }
        catch (ValidationException exception)
        {
            return Results.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Problem("This participant cannot perform that action.", statusCode: StatusCodes.Status403Forbidden);
        }
    }

    public sealed record ParticipantResponse(string Role, string Name, int DepartmentId, string Department);
    public sealed record SubmitRequest(int BudgetId, Draft? Draft);
    public sealed record DecisionRequest(string? Outcome, string? Comment);
}
