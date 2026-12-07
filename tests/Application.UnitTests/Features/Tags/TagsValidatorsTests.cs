
using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Commands.RestoreTag;
using CoMind.Application.Features.Tags.Commands.UpdateTag;
using Shouldly;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Tags;

public sealed class TagsValidatorsTests
{
    [Fact]
    public void CreateTagValidator_ShouldAcceptValidCommand()
    {
        var validator = new CreateTagCommandValidator();

        var result = validator.Validate(
            new CreateTagCommand("Test tag", "#FFFFFF"));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void CreateTagValidator_ShouldRejectEmptyName()
    {
        var validator = new CreateTagCommandValidator();

        var result = validator.Validate(
            new CreateTagCommand("", "#FFFFFF"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Name");
    }

    [Fact]
    public void CreateTagValidator_ShouldRejectNameLongerThan50Characters()
    {
        var validator = new CreateTagCommandValidator();

        var result = validator.Validate(
            new CreateTagCommand(new string('a', 51), "#FFFFFF"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Name");
    }

    [Fact]
    public void CreateTagValidator_ShouldRejectEmptyColor()
    {
        var validator = new CreateTagCommandValidator();

        var result = validator.Validate(
            new CreateTagCommand("Test", ""));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Color");
    }

    [Fact]
    public void DeleteTagValidator_ShouldAcceptValidCommand()
    {
        var validator = new DeleteTagCommandValidator();

        validator.Validate(new DeleteTagCommand(Guid.NewGuid()))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void DeleteTagValidator_ShouldRejectEmptyId()
    {
        var validator = new DeleteTagCommandValidator();

        var result = validator.Validate(new DeleteTagCommand(Guid.Empty));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "TagId");
    }

    [Fact]
    public void RestoreTagValidator_ShouldAcceptValidCommand()
    {
        var validator = new RestoreTagCommandValidator();

        validator.Validate(new RestoreTagCommand(Guid.NewGuid()))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void RestoreTagValidator_ShouldRejectEmptyId()
    {
        var validator = new RestoreTagCommandValidator();

        var result = validator.Validate(new RestoreTagCommand(Guid.Empty));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "TagId");
    }

    [Fact]
    public void UpdateTagValidator_ShouldAcceptValidCommand()
    {
        var validator = new UpdateTagCommandValidator();

        var result = validator.Validate(
            new UpdateTagCommand(Guid.NewGuid(), "Updated", null));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void UpdateTagValidator_ShouldRejectEmptyId()
    {
        var validator = new UpdateTagCommandValidator();

        var result = validator.Validate(
            new UpdateTagCommand(Guid.Empty, "Updated", null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "TagId");
    }

    [Fact]
    public void UpdateTagValidator_ShouldRejectEmptyName()
    {
        var validator = new UpdateTagCommandValidator();

        var result = validator.Validate(
            new UpdateTagCommand(Guid.NewGuid(), "", null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Name");
    }

    [Fact]
    public void UpdateTagValidator_ShouldRejectNameLongerThan50Characters()
    {
        var validator = new UpdateTagCommandValidator();

        var result = validator.Validate(
            new UpdateTagCommand(Guid.NewGuid(), new string('a', 51), null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(x => x.PropertyName == "Name");
    }
}
