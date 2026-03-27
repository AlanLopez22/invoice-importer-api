using System.ComponentModel;
using FluentAssertions;
using InvoiceImporter.SharedKernel.Common.Collections;

namespace InvoiceImporter.Tests.SharedKernel;

public class SortCriteriaHelperTests
{
    [Fact]
    public void GetSortCriteria_WithNullExpression_ShouldReturnEmpty()
    {
        var result = SortCriteriaHelper.GetSortCriteria(null!);

        result.Should().BeEmpty();
    }

    [Fact]
    public void GetSortCriteria_WithEmptyExpression_ShouldReturnEmpty()
    {
        var result = SortCriteriaHelper.GetSortCriteria(string.Empty);

        result.Should().BeEmpty();
    }

    [Fact]
    public void GetSortCriteria_WithSingleAscendingField_ShouldParse()
    {
        var result = SortCriteriaHelper.GetSortCriteria("name");

        result.Should().ContainSingle();
        result.First().Name.Should().Be("name");
        result.First().Direction.Should().Be(ListSortDirection.Ascending);
    }

    [Fact]
    public void GetSortCriteria_WithExplicitAscending_ShouldParse()
    {
        var result = SortCriteriaHelper.GetSortCriteria("+name");

        result.Should().ContainSingle();
        result.First().Name.Should().Be("name");
        result.First().Direction.Should().Be(ListSortDirection.Ascending);
    }

    [Fact]
    public void GetSortCriteria_WithDescendingPrefix_ShouldParse()
    {
        var result = SortCriteriaHelper.GetSortCriteria("-createdOn");

        result.Should().ContainSingle();
        result.First().Name.Should().Be("createdOn");
        result.First().Direction.Should().Be(ListSortDirection.Descending);
    }

    [Fact]
    public void GetSortCriteria_WithMultipleFields_ShouldParseAll()
    {
        var result = SortCriteriaHelper.GetSortCriteria("name,-createdOn,+status");

        result.Should().HaveCount(3);

        result.ElementAt(0).Name.Should().Be("name");
        result.ElementAt(0).Direction.Should().Be(ListSortDirection.Ascending);

        result.ElementAt(1).Name.Should().Be("createdOn");
        result.ElementAt(1).Direction.Should().Be(ListSortDirection.Descending);

        result.ElementAt(2).Name.Should().Be("status");
        result.ElementAt(2).Direction.Should().Be(ListSortDirection.Ascending);
    }

    [Fact]
    public void GetSortCriteria_WithLeadingWhitespace_ShouldTrimExpression()
    {
        var result = SortCriteriaHelper.GetSortCriteria("  name");

        result.Should().ContainSingle();
        result.First().Name.Should().Be("name");
    }

    [Fact]
    public void GetSortCriteria_WithOnlyPrefix_ShouldSkip()
    {
        var result = SortCriteriaHelper.GetSortCriteria("-");

        result.Should().BeEmpty();
    }

    [Fact]
    public void ListQuery_GetSortCriteria_ShouldDelegateToHelper()
    {
        var query = new ListQuery("-name,+date", "search");

        var result = query.GetSortCriteria();

        result.Should().HaveCount(2);
    }

    [Fact]
    public void ListQuery_GetSortCriteria_WithNullQuery_ShouldThrow()
    {
        ListQuery query = null!;

        var act = () => query.GetSortCriteria();

        act.Should().Throw<ArgumentNullException>();
    }
}
