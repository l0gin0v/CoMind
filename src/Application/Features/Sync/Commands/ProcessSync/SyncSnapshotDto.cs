namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record SyncSnapshotDto(
    NoteSnapshotDto? Note,
    TagSnapshotDto? Tag,
    CommentSnapshotDto? Comment);
