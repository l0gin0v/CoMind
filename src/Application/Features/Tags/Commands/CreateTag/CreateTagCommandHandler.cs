namespace CoMind.Application.Features.Tags.Commands.CreateTag;

public sealed class CreateTagCommandHandler(
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<CreateTagCommand, Guid>
{
    public async Task<Guid> Handle(
        CreateTagCommand request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var tag = Tag.Create(
            userId,
            request.Name,
            Color.From(request.Color));

        await tagRepository.AddAsync(tag, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return tag.Id;
    }
}
