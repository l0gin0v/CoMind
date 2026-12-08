namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record SyncRequestDto(
    IReadOnlyList<SyncOperationDto> Operations);
