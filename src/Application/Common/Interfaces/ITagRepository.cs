namespace CoMind.Application.Common.Interfaces;

public interface ITagRepository
{
    Task<Tag?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Tag>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<bool> HasNotesAsync(
        Guid tagId,
        CancellationToken cancellationToken);

    Task AddAsync(Tag tag, CancellationToken cancellationToken);

    void Update(Tag tag);
}
