using FluentAssertions;
using InvoiceImporter.SharedKernel.Common.Collections;

namespace InvoiceImporter.Tests.SharedKernel;

public class ListResultTests
{
    private static readonly string[] ExpectedStringItems = ["x", "y"];
    private static readonly int[] ExpectedIntItems = [1, 2, 3];

    [Fact]
    public void Constructor_WithList_ShouldPreserveItems()
    {
        var items = new List<string> { "a", "b", "c" };

        var result = new ListResult<string>(items);

        result.Items.Should().BeEquivalentTo("a", "b", "c");
    }

    [Fact]
    public void Constructor_WithEnumerable_ShouldMaterialize()
    {
        IEnumerable<int> items = Enumerable.Range(1, 3);

        var result = new ListResult<int>(items);

        result.Items.Should().BeEquivalentTo(ExpectedIntItems);
    }

    [Fact]
    public void Constructor_WithNull_ShouldThrow()
    {
        var act = () => new ListResult<string>(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithEmptyEnumerable_ShouldReturnEmptyList()
    {
        var result = new ListResult<string>([]);

        result.Items.Should().BeEmpty();
    }

    [Fact]
    public void From_ShouldCreateListResult()
    {
        var result = ListResult.From(ExpectedStringItems);

        result.Items.Should().HaveCount(2);
        result.Items.Should().BeEquivalentTo("x", "y");
    }
}
