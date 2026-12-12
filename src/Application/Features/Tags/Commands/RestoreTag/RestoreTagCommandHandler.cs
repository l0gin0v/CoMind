namespace CoMind.Application.Features.Tags.Commands.RestoreTag;

public sealed class RestoreTagCommandHandler(
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<RestoreTagCommand>
{
    public async Task Handle(
        RestoreTagCommand request,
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

        tag.Restore(userId);

        tagRepository.Update(tag);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
