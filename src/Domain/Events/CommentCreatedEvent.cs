namespace CoMind.Domain.Events;

public sealed record CommentCreatedEvent(Guid CommentId, Guid NoteId, string AuthorId) : Event;
