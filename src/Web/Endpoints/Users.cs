using CoMind.Infrastructure.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CoMind.Web.Endpoints;

public class Users : IEndpointGroup
{
    
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.AddEndpointFilter<AntiforgeryEndpointFilter>();

        groupBuilder.MapGet(
                "/antiforgery-token",
                GetAntiforgeryToken)
            .WithSummary("Get an antiforgery token")
            .AllowAnonymous();

        groupBuilder.MapIdentityApi<ApplicationUser>();

        groupBuilder.MapPost(Logout, "logout")
            .RequireAuthorization();
    }

    [EndpointSummary("Log out")]
    [EndpointDescription("Logs out the current user by clearing the authentication cookie.")]
    public static async Task<Ok> Logout(
        SignInManager<ApplicationUser> signInManager)
    {
        await signInManager.SignOutAsync();
        return TypedResults.Ok();
    }
    
    public static IResult GetAntiforgeryToken(
        IAntiforgery antiforgery,
        HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";

        var tokens = antiforgery.GetAndStoreTokens(context);

        return Results.Ok(new
        {
            token = tokens.RequestToken
        });
    }
}
