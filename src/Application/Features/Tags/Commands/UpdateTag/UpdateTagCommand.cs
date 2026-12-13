namespace CoMind.Application.Features.Tags.Commands.UpdateTag;

public sealed record UpdateTagCommand(
    Guid TagId,
    string Name,
    string? Color) : IRequest;
