using CoMind.Application.Common.Interfaces;

namespace CoMind.Application.FunctionalTests.Common;

public sealed class TestCurrentUser : IUser
{
    public string? Id { get; set; }
}
