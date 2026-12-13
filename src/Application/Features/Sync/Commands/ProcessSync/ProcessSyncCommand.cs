namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record ProcessSyncCommand(SyncRequestDto Request)
    : IRequest<SyncResponseDto>;
