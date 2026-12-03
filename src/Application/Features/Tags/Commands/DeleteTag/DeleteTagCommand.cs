namespace CoMind.Application.Features.Tags.Commands.DeleteTag;

public sealed record DeleteTagCommand(Guid TagId) : IRequest;
