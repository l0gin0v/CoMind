namespace CoMind.Application.Features.Tags.Commands.UpdateTag;

public sealed class UpdateTagCommandHandler(
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<UpdateTagCommand>
{
    public async Task Handle(
        UpdateTagCommand request,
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
        
        var newColor = request.Color is null
            ? null
            : Color.From(request.Color);

        tag.Update(request.Name, newColor);

        tagRepository.Update(tag);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
