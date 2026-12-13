namespace CoMind.Application.Common.Interfaces;

public interface ICommentRepository
{
    Task<Comment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Comment>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken);

    Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken);

    void Update(Comment comment);
}
