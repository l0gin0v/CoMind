using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Commands.RestoreTag;
using CoMind.Application.Features.Tags.Commands.UpdateTag;
using CoMind.Application.Features.Tags.Queries;
using CoMind.Application.Features.Tags.Queries.GetArchivedTags;
using CoMind.Application.Features.Tags.Queries.GetTags;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CoMind.Web.Endpoints;

public class Tags : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();
        
        groupBuilder.AddEndpointFilter<AntiforgeryEndpointFilter>();

        groupBuilder.MapGet("/", GetTags)
            .WithName("GetTags")
            .WithSummary("Get active tags");

        groupBuilder.MapGet("/archived", GetArchivedTags)
            .WithName("GetArchivedTags")
            .WithSummary("Get archived tags");

        groupBuilder.MapPost("/", CreateTag)
            .WithName("CreateTag")
            .WithSummary("Create a tag");

        groupBuilder.MapPut("/{id:guid}", UpdateTag)
            .WithName("UpdateTag")
            .WithSummary("Update a tag")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapDelete("/{id:guid}", DeleteTag)
            .WithName("DeleteTag")
            .WithSummary("Archive a tag")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapPost("/{id:guid}/restore", RestoreTag)
            .WithName("RestoreTag")
            .WithSummary("Restore an archived tag")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<TagDto>>> GetTags(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var tags = await sender.Send(new GetTagsQuery(), cancellationToken);
        return TypedResults.Ok(tags);
    }

    private static async Task<Ok<IReadOnlyList<TagDto>>> GetArchivedTags(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var tags = await sender.Send(new GetArchivedTagsQuery(), cancellationToken);
        return TypedResults.Ok(tags);
    }

    private static async Task<Created<Guid>> CreateTag(
        ISender sender,
        [FromBody] CreateTagCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return TypedResults.Created($"/api/Tags/{id}", id);
    }

    private static async Task<Results<NoContent, BadRequest>> UpdateTag(
        Guid id,
        ISender sender,
        [FromBody] UpdateTagCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TagId)
            return TypedResults.BadRequest();

        await sender.Send(command, cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> DeleteTag(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteTagCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> RestoreTag(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RestoreTagCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }
}
