using CoMind.Domain.Entities;
using CoMind.Domain.Events;
using CoMind.Domain.Exceptions;
using CoMind.Domain.ValueObjects;

namespace CoMind.Domain.UnitTests.Entities;

public class TagTests
{
    // ===== Create =====

    [Fact]
    public void Create_WithValidData_ReturnsTag()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.Id.Should().NotBe(Guid.Empty);
        tag.UserId.Should().Be("user-1");
        tag.Name.Value.Should().Be("c#");
        tag.Color.Should().Be(Color.Red);
    }

    [Fact]
    public void Create_WithoutColor_ReturnsTag()
    {
        var tag = Tag.Create("user-1", "C#");

        tag.Color.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyUserId_Throws(string? userId)
    {
        var act = () => Tag.Create(userId!, "c#");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithInvalidName_Throws()
    {
        var act = () => Tag.Create("user-1", "");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_RaisesTagCreatedEvent()
    {
        var tag = Tag.Create("user-1", "C#");

        tag.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TagCreatedEvent>()
            .Which.TagId.Should().Be(tag.Id);

        var evt = tag.DomainEvents
            .OfType<TagCreatedEvent>()
            .Single();

        evt.NameValue.Should().Be("c#");
        evt.UserId.Should().Be("user-1");
    }
    
    [Fact]
    public void Create_TrimsUserId()
    {
        var tag = Tag.Create("  user-1  ", "C#");

        tag.UserId.Should().Be("user-1");
    }

    [Fact]
    public void Create_RaisesTagCreatedEventWithTrimmedUserId()
    {
        var tag = Tag.Create("  user-1  ", "C#");

        var evt = tag.DomainEvents
            .OfType<TagCreatedEvent>()
            .Single();

        evt.UserId.Should().Be("user-1");
    }
    
    // ===== Update =====

    [Fact]
    public void Update_WithNewNameAndColor_UpdatesBoth()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.Update("Java", Color.Blue);

        tag.Name.Value.Should().Be("java");
        tag.Color.Should().Be(Color.Blue);
    }

    [Fact]
    public void Update_WithNewNameAndNullColor_RemovesColor()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.Update("Java", null);

        tag.Name.Value.Should().Be("java");
        tag.Color.Should().BeNull();
    }

    [Fact]
    public void Update_WithSameNameAndColor_Throws()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        var act = () => tag.Update("c#", Color.Red);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_WithSameNameAndDifferentColor_UpdatesColor()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.Update("C#", Color.Blue);

        tag.Name.Value.Should().Be("c#");
        tag.Color.Should().Be(Color.Blue);
    }

    [Fact]
    public void Update_WithDifferentNameAndSameColor_UpdatesName()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.Update("Java", Color.Red);

        tag.Name.Value.Should().Be("java");
        tag.Color.Should().Be(Color.Red);
    }

    [Fact]
    public void Update_WithSameNameAndBothColorsNull_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.Update("c#", null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_WithInvalidName_Throws()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        var act = () => tag.Update("", Color.Blue);

        act.Should().Throw<DomainException>();

        tag.Name.Value.Should().Be("c#");
        tag.Color.Should().Be(Color.Red);
    }

    [Fact]
    public void Update_WhenDeleted_Throws()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);
        tag.Delete("user-1");

        var act = () => tag.Update("Java", Color.Blue);

        act.Should().Throw<DomainException>();

        tag.Name.Value.Should().Be("c#");
        tag.Color.Should().Be(Color.Red);
    }

    // ===== Rename =====

    [Fact]
    public void Rename_UpdatesName()
    {
        var tag = Tag.Create("user-1", "старое");

        tag.Rename("Новое");

        tag.Name.Value.Should().Be("новое");
    }

    [Fact]
    public void Rename_TrimsAndNormalizesName()
    {
        var tag = Tag.Create("user-1", "старое");

        tag.Rename("  НОВОЕ  ");

        tag.Name.Value.Should().Be("новое");
    }

    [Fact]
    public void Rename_WithSameName_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.Rename("c#");

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithEmptyName_Throws(string? name)
    {
        var tag = Tag.Create("user-1", "старое");

        var act = () => tag.Rename(name!);

        act.Should().Throw<DomainException>();
    }
    
    [Fact]
    public void Rename_WhenDeleted_Throws()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        var act = () => tag.Rename("Java");

        act.Should().Throw<DomainException>();
    }

    // ===== ChangeColor =====

    [Fact]
    public void ChangeColor_UpdatesColor()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.ChangeColor(Color.Blue);

        tag.Color.Should().Be(Color.Blue);
    }

    [Fact]
    public void ChangeColor_CanRemoveColor()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.ChangeColor(null);

        tag.Color.Should().BeNull();
    }

    [Fact]
    public void ChangeColor_CanSetColorAfterRemovingIt()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        tag.ChangeColor(null);
        tag.ChangeColor(Color.Blue);

        tag.Color.Should().Be(Color.Blue);
    }

    [Fact]
    public void ChangeColor_WithSameColor_Throws()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);

        var act = () => tag.ChangeColor(Color.Red);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void ChangeColor_WithBothColorsNull_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.ChangeColor(null);

        act.Should().Throw<DomainException>();
    }
    
    [Fact]
    public void ChangeColor_WhenDeleted_Throws()
    {
        var tag = Tag.Create("user-1", "C#", Color.Red);
        tag.Delete("user-1");

        var act = () => tag.ChangeColor(Color.Blue);

        act.Should().Throw<DomainException>();
    }
    
    // ===== Delete =====
    
    [Fact]
    public void Delete_ByOwner_SoftDeletesTag()
    {
        var tag = Tag.Create("user-1", "C#");

        tag.Delete("user-1");

        tag.IsDeleted.Should().BeTrue();
        tag.DeletedAt.Should().NotBeNull();
        tag.DeletedBy.Should().Be("user-1");
    }

    [Fact]
    public void Delete_TrimsDeletedBy()
    {
        var tag = Tag.Create("user-1", "C#");

        tag.Delete("  user-1  ");

        tag.DeletedBy.Should().Be("user-1");
    }

    [Fact]
    public void Delete_ByAnotherUser_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.Delete("user-2");

        act.Should().Throw<DomainException>();
        tag.IsDeleted.Should().BeFalse();
        tag.DeletedAt.Should().BeNull();
        tag.DeletedBy.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Delete_WithEmptyDeletedBy_Throws(string? deletedBy)
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.Delete(deletedBy!);

        act.Should().Throw<DomainException>();
        tag.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Delete_WhenAlreadyDeleted_Throws()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        var act = () => tag.Delete("user-1");

        act.Should().Throw<DomainException>();
    }
    
    // ===== Restore =====
    
    [Fact]
    public void Restore_ByOwner_ClearsDeletionData()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        tag.Restore("user-1");

        tag.IsDeleted.Should().BeFalse();
        tag.DeletedAt.Should().BeNull();
        tag.DeletedBy.Should().BeNull();
    }

    [Fact]
    public void Restore_TrimsRestoredBy()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        tag.Restore("  user-1  ");

        tag.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Restore_ByAnotherUser_Throws()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        var deletedAt = tag.DeletedAt;
        var deletedBy = tag.DeletedBy;

        var act = () => tag.Restore("user-2");

        act.Should().Throw<DomainException>();
        tag.IsDeleted.Should().BeTrue();
        tag.DeletedAt.Should().Be(deletedAt);
        tag.DeletedBy.Should().Be(deletedBy);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Restore_WithEmptyRestoredBy_Throws(string? restoredBy)
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        var act = () => tag.Restore(restoredBy!);

        act.Should().Throw<DomainException>();
        tag.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Restore_WhenNotDeleted_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.Restore("user-1");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Restore_AllowsEditingAgain()
    {
        var tag = Tag.Create("user-1", "C#");
        tag.Delete("user-1");

        tag.Restore("user-1");
        tag.Rename("Java");

        tag.Name.Value.Should().Be("java");
    }
    
    // ===== ApplyServerVersion =====
    
    [Fact]
    public void ApplyServerVersion_WithNextVersion_UpdatesSyncVersion()
    {
        var tag = Tag.Create("user-1", "C#");

        tag.ApplyServerVersion(SyncVersion.From(1));

        tag.SyncVersion.Value.Should().Be(1);
    }

    [Fact]
    public void ApplyServerVersion_WithSequentialVersions_UpdatesSyncVersion()
    {
        var tag = Tag.Create("user-1", "C#");

        for (long version = 1; version <= 5; version++)
            tag.ApplyServerVersion(SyncVersion.From(version));

        tag.ApplyServerVersion(SyncVersion.From(6));

        tag.SyncVersion.Value.Should().Be(6);
    }
    
    [Fact]
    public void ApplyServerVersion_WithNull_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.ApplyServerVersion(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ApplyServerVersion_WithUnexpectedVersion_Throws(long version)
    {
        var tag = Tag.Create("user-1", "C#");

        var act = () => tag.ApplyServerVersion(SyncVersion.From(version));

        act.Should().Throw<DomainException>();
        tag.SyncVersion.Value.Should().Be(0);
    }
    
    [Fact]
    public void ApplyServerVersion_WithLowerVersion_Throws()
    {
        var tag = Tag.Create("user-1", "C#");

        for (long version = 1; version <= 5; version++)
            tag.ApplyServerVersion(SyncVersion.From(version));

        var act = () => tag.ApplyServerVersion(SyncVersion.From(4));

        act.Should().Throw<DomainException>();
        tag.SyncVersion.Value.Should().Be(5);
    }
}
