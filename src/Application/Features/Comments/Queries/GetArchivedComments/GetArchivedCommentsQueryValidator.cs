namespace CoMind.Application.Features.Comments.Queries.GetArchivedComments;

public sealed class GetArchivedCommentsQueryValidator
    : AbstractValidator<GetArchivedCommentsQuery>
{
    public GetArchivedCommentsQueryValidator()
    {
        RuleFor(x => x.NoteId)
            .NotEmpty();
    }
}
