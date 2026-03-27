using FluentAssertions;
using InvoiceImporter.Domain;

namespace InvoiceImporter.Tests.Domain;

public class EntityTests
{
    private sealed class TestEvent : BaseEvent;

    private sealed class ConcreteEntity : Entity;

    [Fact]
    public void NewEntity_ShouldHaveGeneratedId()
    {
        var entity = new ConcreteEntity();

        entity.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void NewEntity_ShouldHaveNoDomainEvents()
    {
        var entity = new ConcreteEntity();

        entity.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void AddDomainEvent_ShouldAddEventToCollection()
    {
        var entity = new ConcreteEntity();
        var domainEvent = new TestEvent();

        entity.AddDomainEvent(domainEvent);

        entity.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(domainEvent);
    }

    [Fact]
    public void AddDomainEvent_MultipleTimes_ShouldAddAllEvents()
    {
        var entity = new ConcreteEntity();
        var event1 = new TestEvent();
        var event2 = new TestEvent();

        entity.AddDomainEvent(event1);
        entity.AddDomainEvent(event2);

        entity.DomainEvents.Should().HaveCount(2);
    }

    [Fact]
    public void RemoveDomainEvent_ShouldRemoveSpecificEvent()
    {
        var entity = new ConcreteEntity();
        var event1 = new TestEvent();
        var event2 = new TestEvent();
        entity.AddDomainEvent(event1);
        entity.AddDomainEvent(event2);

        entity.RemoveDomainEvent(event1);

        entity.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(event2);
    }

    [Fact]
    public void ClearDomainEvents_ShouldRemoveAllEvents()
    {
        var entity = new ConcreteEntity();
        entity.AddDomainEvent(new TestEvent());
        entity.AddDomainEvent(new TestEvent());

        entity.ClearDomainEvents();

        entity.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void TwoEntities_ShouldHaveDifferentIds()
    {
        var entity1 = new ConcreteEntity();
        var entity2 = new ConcreteEntity();

        entity1.Id.Should().NotBe(entity2.Id);
    }
}
