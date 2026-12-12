namespace CoMind.Application.Features.Tags.Commands.DeleteTag;

public sealed class DeleteTagCommandHandler(
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<DeleteTagCommand>
{
    public async Task Handle(
        DeleteTagCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var tag = await tagRepository.GetByIdAsync(
            request.TagId,
            cancellationToken);

        if (tag is null)
            throw new NotFoundException(request.TagId.ToString(), "Тег");

        if (!string.Equals(
                tag.UserId,
                userId.Trim(),
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException();
        }

        if (await tagRepository.HasNotesAsync(
                tag.Id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить тег, который назначен заметкам.");
        }

        tag.Delete(userId);

        tagRepository.Update(tag);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
