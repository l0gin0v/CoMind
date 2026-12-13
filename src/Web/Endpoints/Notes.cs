using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.DeleteNote;
using CoMind.Application.Features.Notes.Commands.RestoreNote;
using CoMind.Application.Features.Notes.Commands.UpdateNote;
using CoMind.Application.Features.Notes.Queries;
using CoMind.Application.Features.Notes.Queries.GetArchivedNotes;
using CoMind.Application.Features.Notes.Queries.GetNotes;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CoMind.Web.Endpoints;

public class Notes : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();
        
        groupBuilder.AddEndpointFilter<AntiforgeryEndpointFilter>();

        groupBuilder.MapGet("/", GetNotes)
            .WithName("GetNotes")
            .WithSummary("Get active notes");

        groupBuilder.MapGet("/archived", GetArchivedNotes)
            .WithName("GetArchivedNotes")
            .WithSummary("Get archived notes");

        groupBuilder.MapPost("/", CreateNote)
            .WithName("CreateNote")
            .WithSummary("Create a note");

        groupBuilder.MapPut("/{id:guid}", UpdateNote)
            .WithName("UpdateNote")
            .WithSummary("Update a note")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapDelete("/{id:guid}", DeleteNote)
            .WithName("DeleteNote")
            .WithSummary("Delete a note")
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupBuilder.MapPost("/{id:guid}/restore", RestoreNote)
            .WithName("RestoreNote")
            .WithSummary("Restore an archived note")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<IReadOnlyList<NoteDto>>> GetNotes(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var notes = await sender.Send(new GetNotesQuery(), cancellationToken);
        return TypedResults.Ok(notes);
    }

    private static async Task<Ok<IReadOnlyList<NoteDto>>> GetArchivedNotes(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var notes = await sender.Send(new GetArchivedNotesQuery(), cancellationToken);
        return TypedResults.Ok(notes);
    }

    private static async Task<Created<Guid>> CreateNote(
        ISender sender,
        [FromBody] CreateNoteCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return TypedResults.Created($"/api/Notes/{id}", id);
    }

    private static async Task<Results<NoContent, BadRequest>> UpdateNote(
        Guid id,
        ISender sender,
        [FromBody] UpdateNoteCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.NoteId)
            return TypedResults.BadRequest();

        await sender.Send(command, cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> DeleteNote(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteNoteCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> RestoreNote(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RestoreNoteCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }
}
