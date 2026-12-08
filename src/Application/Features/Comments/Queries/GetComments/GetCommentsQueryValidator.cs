namespace CoMind.Application.Features.Comments.Queries.GetComments;

public sealed class GetCommentsQueryValidator
    : AbstractValidator<GetCommentsQuery>
{
    public GetCommentsQueryValidator()
    {
        RuleFor(x => x.NoteId)
            .NotEmpty();
    }
}
