namespace CoMind.Application.Features.Tags.Commands.RestoreTag;

public sealed record RestoreTagCommand(Guid TagId) : IRequest;
