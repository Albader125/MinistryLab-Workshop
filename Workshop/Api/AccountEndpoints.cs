using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using MinistryLab.Data;

namespace MinistryLab.Api;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/account/login", (HttpContext context, IAntiforgery antiforgery) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            var requestToken = HtmlEncoder.Default.Encode(tokens.RequestToken ?? "");
            var returnUrl = HtmlEncoder.Default.Encode(GetLocalReturnUrl(context.Request.Query["returnUrl"].ToString()));
            var errorMessage = context.Request.Query.ContainsKey("failed")
                ? "<p class=\"error\">Sign-in failed. Check your credentials or contact an administrator.</p>"
                : "";
            var html = $$"""
                <!doctype html>
                <html lang="en">
                <head>
                    <meta charset="utf-8">
                    <meta name="viewport" content="width=device-width, initial-scale=1">
                    <title>Sign in · MinistryLab</title>
                    <style>
                        body { font: 16px Segoe UI, sans-serif; background: #f4f6f8; color: #182230; display: grid; place-items: center; min-height: 100vh; margin: 0; }
                        main { background: white; padding: 2rem; border-radius: 16px; width: min(22rem, calc(100% - 5rem)); }
                        label { display: block; margin: 1rem 0 .4rem; }
                        input { box-sizing: border-box; width: 100%; padding: .75rem; border: 1px solid #ccd3dc; border-radius: 8px; }
                        button { margin-top: 1.5rem; padding: .8rem 1rem; width: 100%; border: 0; border-radius: 8px; background: #215b49; color: white; font-weight: 600; cursor: pointer; }
                        .error { color: #a32626; }
                    </style>
                </head>
                <body><main>
                    <h1>MinistryLab</h1>
                    <p>Sign in with your staff account.</p>
                    {{errorMessage}}
                    <form method="post" action="/account/login">
                        <input type="hidden" name="__RequestVerificationToken" value="{{requestToken}}">
                        <input type="hidden" name="returnUrl" value="{{returnUrl}}">
                        <label for="email">Email</label>
                        <input id="email" name="email" type="email" autocomplete="username" required maxlength="256">
                        <label for="password">Password</label>
                        <input id="password" name="password" type="password" autocomplete="current-password" required>
                        <button type="submit">Sign in</button>
                    </form>
                </main></body>
                </html>
                """;
            return Results.Content(html, "text/html; charset=utf-8");
        }).AllowAnonymous();

        endpoints.MapPost("/account/login", async (
            HttpContext context,
            IAntiforgery antiforgery,
            SignInManager<ApplicationUser> signInManager) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem("The sign-in form expired. Reload the page and try again.", statusCode: StatusCodes.Status400BadRequest);
            }

            var form = await context.Request.ReadFormAsync();
            var email = form["email"].ToString().Trim();
            var password = form["password"].ToString();
            var result = await signInManager.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: true);
            if (!result.Succeeded)
                return Results.Redirect("/account/login?failed=true&returnUrl=" + Uri.EscapeDataString(GetLocalReturnUrl(form["returnUrl"].ToString())));

            return Results.LocalRedirect(GetLocalReturnUrl(form["returnUrl"].ToString()));
        }).AllowAnonymous();

        endpoints.MapPost("/account/logout", async (HttpContext context, IAntiforgery antiforgery,
            SignInManager<ApplicationUser> signInManager) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem("The sign-out form expired. Reload the page and try again.", statusCode: StatusCodes.Status400BadRequest);
            }

            await signInManager.SignOutAsync();
            return Results.Redirect("/");
        }).RequireAuthorization();

        return endpoints;
    }

    private static string GetLocalReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith('/') &&
        !returnUrl.StartsWith("//", StringComparison.Ordinal) &&
        !returnUrl.StartsWith("/\\", StringComparison.Ordinal) &&
        !returnUrl.Contains('\\')
            ? returnUrl
            : "/";
}
