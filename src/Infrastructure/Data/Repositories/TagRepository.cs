using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.Data.Repositories;

public class TagRepository(ApplicationDbContext context) : ITagRepository
{
    public async Task<Tag?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await context.Tags
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Tag>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return await context.Tags
            .Where(t => t.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasNotesAsync(
        Guid tagId,
        CancellationToken cancellationToken)
    {
        return await context.Notes
            .AnyAsync(n => n.TagId == tagId, cancellationToken);
    }

    public async Task AddAsync(
        Tag tag,
        CancellationToken cancellationToken)
    {
        await context.Tags.AddAsync(tag, cancellationToken);
    }

    public void Update(Tag tag)
    {
        context.Entry(tag).State = EntityState.Modified;
    }
}
