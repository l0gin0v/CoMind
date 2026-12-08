namespace CoMind.Application.Common.Interfaces;

public interface INoteRepository
{
    Task<Note?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Note>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken);

    Task AddAsync(Note note, CancellationToken cancellationToken);

    void Update(Note note);
}
