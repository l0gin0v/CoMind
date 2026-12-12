using CoMind.Application.Features.Sync.Commands.ProcessSync;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CoMind.Web.Endpoints;

public sealed class Sync : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();
        
        groupBuilder.AddEndpointFilter<AntiforgeryEndpointFilter>();

        groupBuilder.MapPost(Process, "/")
            .WithSummary("Process synchronization batch")
            .WithDescription(
                "Processes up to 100 synchronization operations for the authenticated user.");
    }

    public static async Task<Ok<SyncResponseDto>> Process(
        ISender sender,
        SyncRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(
            new ProcessSyncCommand(request),
            cancellationToken);

        return TypedResults.Ok(response);
    }
}
