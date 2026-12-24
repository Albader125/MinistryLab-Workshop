using System.Security.Claims;
using Microsoft.AspNetCore.StaticAssets;

namespace MinistryLab.Services;

/// <summary>Keeps signed-in people on the password page until they replace the password they were given.</summary>
public static class PasswordRequirement
{
    // Stored in AspNetUserClaims once someone picks a password. Accounts without it, old or new, must still choose one.
    public static readonly Claim Chosen = new("password_chosen", "true");

    public static bool HasChosenPassword(this ClaimsPrincipal user) => user.HasClaim(Chosen.Type, Chosen.Value);

    public static IApplicationBuilder UsePasswordRequirement(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated != true || context.User.HasChosenPassword() || IsAllowed(context))
        {
            await next(context);
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api"))
            await Results.Problem("Choose your own password at /account/password first.",
                statusCode: StatusCodes.Status403Forbidden).ExecuteAsync(context);
        else
            context.Response.Redirect("/account/password");
    });

    // Styles and scripts are matched by endpoint type, not file extension, so downloads such as the CSV report stay blocked.
    private static bool IsAllowed(HttpContext context) =>
        context.Request.Path.StartsWithSegments("/account") ||
        context.GetEndpoint()?.Metadata.GetMetadata<StaticAssetDescriptor>() is not null ||
        context.Request.Path.StartsWithSegments("/_framework");
}
