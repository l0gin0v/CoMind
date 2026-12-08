using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.Data.Repositories;

public class NoteRepository(ApplicationDbContext context) : INoteRepository
{
    public async Task<Note?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await context.Notes
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Note>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return await context.Notes
            .Where(n => n.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Note note,
        CancellationToken cancellationToken)
    {
        await context.Notes.AddAsync(note, cancellationToken);
    }

    public void Update(Note note)
    {
        context.Entry(note).State = EntityState.Modified;
    }
}
