using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinistryLab.Models;
using MinistryLab.Services;

namespace MinistryLab.Api;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapWorkshopApi(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api/v1").RequireAuthorization();

        api.MapGet("/me", async (HttpContext context, CurrentParticipant current) =>
        {
            var viewer = await current.Resolve(context.User);
            return viewer is null ? Results.Forbid() : Results.Ok(viewer);
        });

        api.MapGet("/workspace", async (HttpContext context, CurrentParticipant current, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            return viewer is null ? Results.Forbid() : Results.Ok(await ledger.Read(viewer));
        });

        api.MapGet("/requests", async (HttpContext context, CurrentParticipant current, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            return viewer is null ? Results.Forbid() : Results.Ok((await ledger.Read(viewer)).Tickets);
        });

        api.MapGet("/requests/{id:int}", async (int id, HttpContext context, CurrentParticipant current, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            if (viewer is null) return Results.Forbid();
            var ticket = (await ledger.Read(viewer)).Tickets.FirstOrDefault(request => request.Id == id);
            return ticket is null ? Results.NotFound() : Results.Ok(ticket);
        });

        api.MapPost("/requests", async (HttpContext context, CurrentParticipant current,
            [FromBody] SubmitRequest? request, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            if (viewer is null || viewer.Role != "Employee") return Results.Forbid();
            if (request?.Draft is null) return Results.Problem("A request draft is required.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                var id = await ledger.Submit(viewer, request.BudgetId, request.Draft);
                return Results.Created($"/api/v1/requests/{id}", new { id, reference = $"BR-{id:D5}" });
            });
        }).RequireAuthorization(new AuthorizeAttribute { Roles = "Employee" });

        api.MapPost("/requests/{id:int}/decisions", async (int id, HttpContext context,
            CurrentParticipant current, [FromBody] DecisionRequest? decision, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            if (viewer is null || viewer.Role != "Approver") return Results.Forbid();
            if (decision is null || !Enum.TryParse<Stage>(decision.Outcome, true, out var outcome))
                return Results.Problem("Outcome must be Approved or Rejected.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                await ledger.Decide(viewer, id, outcome, decision.Comment ?? "");
                return Results.NoContent();
            });
        }).RequireAuthorization(new AuthorizeAttribute { Roles = "Approver" });

        api.MapPost("/requests/{id:int}/payment", async (int id, HttpContext context,
            CurrentParticipant current, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            if (viewer is null || viewer.Role != "Finance") return Results.Forbid();
            return await Execute(async () =>
            {
                await ledger.Pay(viewer, id);
                return Results.NoContent();
            });
        }).RequireAuthorization(new AuthorizeAttribute { Roles = "Finance" });

        api.MapPost("/budget-transfers", async (HttpContext context, CurrentParticipant current,
            [FromBody] TransferDraft? transfer, ILedger ledger) =>
        {
            var viewer = await current.Resolve(context.User);
            if (viewer is null || viewer.Role != "Finance") return Results.Forbid();
            if (transfer is null) return Results.Problem("A transfer draft is required.", statusCode: StatusCodes.Status400BadRequest);

            return await Execute(async () =>
            {
                await ledger.Transfer(viewer, transfer);
                return Results.NoContent();
            });
        }).RequireAuthorization(new AuthorizeAttribute { Roles = "Finance" });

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

    public sealed record SubmitRequest(int BudgetId, Draft? Draft);
    public sealed record DecisionRequest(string? Outcome, string? Comment);
}
