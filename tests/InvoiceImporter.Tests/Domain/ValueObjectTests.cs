using FluentAssertions;
using InvoiceImporter.Domain;

namespace InvoiceImporter.Tests.Domain;

public class ValueObjectTests
{
    private sealed class Address : ValueObject
    {
        public string Street { get; }
        public string City { get; }

        public Address(string street, string city)
        {
            Street = street;
            City = city;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Street;
            yield return City;
        }
    }

    private sealed class Money : ValueObject
    {
        public decimal Amount { get; }
        public string Currency { get; }

        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    [Fact]
    public void Equals_WithSameValues_ShouldBeTrue()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("123 Main St", "Springfield");

        address1.Equals(address2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentValues_ShouldBeFalse()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("456 Oak Ave", "Springfield");

        address1.Equals(address2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentType_ShouldBeFalse()
    {
        var address = new Address("123 Main St", "Springfield");
        var money = new Money(10m, "USD");

        address.Equals(money).Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_WithSameValues_ShouldBeTrue()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("123 Main St", "Springfield");

        (address1 == address2).Should().BeTrue();
    }

    [Fact]
    public void InequalityOperator_WithDifferentValues_ShouldBeTrue()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("456 Oak Ave", "Springfield");

        (address1 != address2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ShouldBeEqual()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("123 Main St", "Springfield");

        address1.GetHashCode().Should().Be(address2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentValues_ShouldNotBeEqual()
    {
        var address1 = new Address("123 Main St", "Springfield");
        var address2 = new Address("456 Oak Ave", "Shelbyville");

        address1.GetHashCode().Should().NotBe(address2.GetHashCode());
    }
}
