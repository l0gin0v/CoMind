namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record SyncResponseDto(
    IReadOnlyList<SyncResultDto> Results);
