using CoMind.Application.Common.Behaviours;
using CoMind.Application.Common.Interfaces;
using CoMind.Application.Common.Security;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using Xunit;
using ApplicationValidationException = 
    CoMind.Application.Common.Exceptions.ValidationException;

namespace CoMind.Application.UnitTests.Common.Behaviours;

public class CommonBehavioursTests
{
    private const string UserId = "user-1";

    private readonly Mock<IUser> _user = new();

    public CommonBehavioursTests()
    {
        _user.Setup(x => x.Id).Returns(UserId);
    }

    public sealed record AuthorizedRequest
    {
        [Authorize]
        public sealed record Request;
    }

    public sealed record AnonymousRequest;

    #region AuthorizationBehaviour

    [Fact]
    public async Task AuthorizationBehaviour_ShouldCallNext_WhenRequestRequiresAuthorizationAndUserExists()
    {
        var behaviour = new AuthorizationBehaviour<AuthorizedRequest.Request, string>(
            _user.Object);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("result");
        };

        var result = await behaviour.Handle(
            new AuthorizedRequest.Request(),
            next,
            CancellationToken.None);

        result.ShouldBe("result");
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task AuthorizationBehaviour_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.Setup(x => x.Id).Returns((string?)null);

        var behaviour = new AuthorizationBehaviour<AuthorizedRequest.Request, string>(
            _user.Object);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => behaviour.Handle(
                new AuthorizedRequest.Request(),
                next,
                CancellationToken.None));
    }

    [Fact]
    public async Task AuthorizationBehaviour_ShouldThrow_WhenUserIdIsWhitespace()
    {
        _user.Setup(x => x.Id).Returns("   ");

        var behaviour = new AuthorizationBehaviour<AuthorizedRequest.Request, string>(
            _user.Object);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => behaviour.Handle(
                new AuthorizedRequest.Request(),
                next,
                CancellationToken.None));
    }

    [Fact]
    public async Task AuthorizationBehaviour_ShouldCallNext_WhenRequestDoesNotRequireAuthorization()
    {
        _user.Setup(x => x.Id).Returns((string?)null);

        var behaviour = new AuthorizationBehaviour<AnonymousRequest, string>(
            _user.Object);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("result");
        };

        var result = await behaviour.Handle(
            new AnonymousRequest(),
            next,
            CancellationToken.None);

        result.ShouldBe("result");
        nextCalled.ShouldBeTrue();
    }

    #endregion

    #region LoggingBehaviour

    [Fact]
    public async Task LoggingBehaviour_ShouldLogRequestNameAndUserId()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new LoggingBehaviour<AnonymousRequest>(
            logger.Object,
            _user.Object);

        await behaviour.Process(
            new AnonymousRequest(),
            CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains(nameof(AnonymousRequest)) &&
                    state.ToString()!.Contains(UserId)),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task LoggingBehaviour_ShouldLogNullUserId_WhenUserIsNotAuthenticated()
    {
        _user.Setup(x => x.Id).Returns((string?)null);

        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new LoggingBehaviour<AnonymousRequest>(
            logger.Object,
            _user.Object);

        await behaviour.Process(
            new AnonymousRequest(),
            CancellationToken.None);

        logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains(nameof(AnonymousRequest))),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region PerformanceBehaviour

    [Fact]
    public async Task PerformanceBehaviour_ShouldReturnResponse_WhenExecutionIsFast()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new PerformanceBehaviour<AnonymousRequest, string>(
            logger.Object,
            _user.Object);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        var result = await behaviour.Handle(
            new AnonymousRequest(),
            next,
            CancellationToken.None);

        result.ShouldBe("result");

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task PerformanceBehaviour_ShouldLogWarning_WhenExecutionExceeds500Milliseconds()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new PerformanceBehaviour<AnonymousRequest, string>(
            logger.Object,
            _user.Object);

        RequestHandlerDelegate<string> next = async _ =>
        {
            await Task.Delay(600);
            return "result";
        };

        var result = await behaviour.Handle(
            new AnonymousRequest(),
            next,
            CancellationToken.None);

        result.ShouldBe("result");

        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains(nameof(AnonymousRequest)) &&
                    state.ToString()!.Contains(UserId)),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task PerformanceBehaviour_ShouldPropagateException_WhenNextThrows()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new PerformanceBehaviour<AnonymousRequest, string>(
            logger.Object,
            _user.Object);

        var expectedException = new InvalidOperationException("Test exception");

        RequestHandlerDelegate<string> next =
            _ => Task.FromException<string>(expectedException);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => behaviour.Handle(
                new AnonymousRequest(),
                next,
                CancellationToken.None));

        exception.ShouldBeSameAs(expectedException);
    }

    #endregion

    #region UnhandledExceptionBehaviour

    [Fact]
    public async Task UnhandledExceptionBehaviour_ShouldReturnResponse_WhenNextSucceeds()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new UnhandledExceptionBehaviour<AnonymousRequest, string>(
            logger.Object);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        var result = await behaviour.Handle(
            new AnonymousRequest(),
            next,
            CancellationToken.None);

        result.ShouldBe("result");

        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task UnhandledExceptionBehaviour_ShouldLogAndRethrowException()
    {
        var logger = new Mock<ILogger<AnonymousRequest>>();

        var behaviour = new UnhandledExceptionBehaviour<AnonymousRequest, string>(
            logger.Object);

        var expectedException = new InvalidOperationException("Test exception");

        RequestHandlerDelegate<string> next =
            _ => Task.FromException<string>(expectedException);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => behaviour.Handle(
                new AnonymousRequest(),
                next,
                CancellationToken.None));

        exception.ShouldBeSameAs(expectedException);

        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state.ToString()!.Contains(nameof(AnonymousRequest))),
                expectedException,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region ValidationBehaviour

    public sealed class ValidRequest
    {
        public string Name { get; init; } = string.Empty;
    }

    private sealed class ValidRequestValidator : AbstractValidator<ValidRequest>
    {
        public ValidRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
        }
    }

    private sealed class InvalidRequestValidator : AbstractValidator<ValidRequest>
    {
        public InvalidRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x.Name).MinimumLength(5);
        }
    }

    [Fact]
    public async Task ValidationBehaviour_ShouldCallNext_WhenThereAreNoValidators()
    {
        var behaviour = new ValidationBehaviour<ValidRequest, string>(
            Enumerable.Empty<IValidator<ValidRequest>>());

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("result");
        };

        var result = await behaviour.Handle(
            new ValidRequest { Name = "Valid" },
            next,
            CancellationToken.None);

        result.ShouldBe("result");
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidationBehaviour_ShouldCallNext_WhenRequestIsValid()
    {
        var behaviour = new ValidationBehaviour<ValidRequest, string>(
            [new ValidRequestValidator()]);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("result");
        };

        var result = await behaviour.Handle(
            new ValidRequest { Name = "Valid" },
            next,
            CancellationToken.None);

        result.ShouldBe("result");
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidationBehaviour_ShouldThrow_WhenRequestIsInvalid()
    {
        var behaviour = new ValidationBehaviour<ValidRequest, string>(
            [new InvalidRequestValidator()]);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("result");
        };

        var exception = await Should.ThrowAsync<ApplicationValidationException>(
            () => behaviour.Handle(
                new ValidRequest { Name = "" },
                next,
                CancellationToken.None));

        exception.Errors.ShouldContainKey("Name");
        exception.Errors["Name"].Length.ShouldBe(2);
        nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidationBehaviour_ShouldCollectErrorsFromMultipleValidators()
    {
        var validators = new IValidator<ValidRequest>[]
        {
            new InvalidRequestValidator(),
            new InvalidRequestValidator()
        };

        var behaviour = new ValidationBehaviour<ValidRequest, string>(validators);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        var exception = await Should.ThrowAsync<ApplicationValidationException>(
            () => behaviour.Handle(
                new ValidRequest { Name = "" },
                next,
                CancellationToken.None));

        exception.Errors.ShouldContainKey("Name");
        exception.Errors["Name"].Length.ShouldBe(4);
    }

    [Fact]
    public async Task ValidationBehaviour_ShouldPropagateCancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        var behaviour = new ValidationBehaviour<ValidRequest, string>(
            [new ValidRequestValidator()]);

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult("result");

        await Should.ThrowAsync<OperationCanceledException>(
            () => behaviour.Handle(
                new ValidRequest { Name = "Valid" },
                next,
                cancellationTokenSource.Token));
    }

    #endregion
}
