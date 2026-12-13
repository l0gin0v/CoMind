using CoMind.Application.Features.Comments.Commands.CreateComment;
using CoMind.Application.Features.Comments.Commands.DeleteComment;
using CoMind.Application.Features.Comments.Commands.RestoreComment;
using CoMind.Application.Features.Comments.Commands.UpdateComment;
using CoMind.Application.Features.Comments.Queries;
using CoMind.Application.Features.Comments.Queries.GetArchivedComments;
using CoMind.Application.Features.Comments.Queries.GetComments;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CoMind.Web.Endpoints;

public sealed class Comments : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();

        groupBuilder.AddEndpointFilter<AntiforgeryEndpointFilter>();

        groupBuilder.MapGet("/", GetComments)
            .WithName("GetComments")
            .WithSummary("Get active comments for a note")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapGet("/archived", GetArchivedComments)
            .WithName("GetArchivedComments")
            .WithSummary("Get archived comments for a note")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapPost("/", CreateComment)
            .WithName("CreateComment")
            .WithSummary("Create a comment")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapPut("/{id:guid}", UpdateComment)
            .WithName("UpdateComment")
            .WithSummary("Update a comment")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapDelete("/{id:guid}", DeleteComment)
            .WithName("DeleteComment")
            .WithSummary("Delete a comment")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapPost("/{id:guid}/restore", RestoreComment)
            .WithName("RestoreComment")
            .WithSummary("Restore an archived comment")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<CommentDto>>> GetComments(
        Guid noteId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var comments = await sender.Send(
            new GetCommentsQuery(noteId),
            cancellationToken);

        return TypedResults.Ok(comments);
    }

    private static async Task<Ok<IReadOnlyList<CommentDto>>> GetArchivedComments(
        Guid noteId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var comments = await sender.Send(
            new GetArchivedCommentsQuery(noteId),
            cancellationToken);

        return TypedResults.Ok(comments);
    }

    private static async Task<Created<Guid>> CreateComment(
        ISender sender,
        [FromBody] CreateCommentCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);

        return TypedResults.Created($"/api/Comments/{id}", id);
    }

    private static async Task<Results<NoContent, BadRequest>> UpdateComment(
        Guid id,
        ISender sender,
        [FromBody] UpdateCommentCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.CommentId)
            return TypedResults.BadRequest();

        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<NoContent> DeleteComment(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(
            new DeleteCommentCommand(id),
            cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<NoContent> RestoreComment(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(
            new RestoreCommentCommand(id),
            cancellationToken);

        return TypedResults.NoContent();
    }
}
