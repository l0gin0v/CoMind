using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.Data.Repositories;

public class CommentRepository(ApplicationDbContext context) : ICommentRepository
{
    public async Task<Comment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await context.Comments
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Comment>> GetByNoteIdAsync(
        Guid noteId,
        CancellationToken cancellationToken)
    {
        return await context.Comments
            .Where(c => c.NoteId == noteId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Comment comment,
        CancellationToken cancellationToken)
    {
        await context.Comments.AddAsync(comment, cancellationToken);
    }

    public void Update(Comment comment)
    {
        context.Entry(comment).State = EntityState.Modified;
    }
}
