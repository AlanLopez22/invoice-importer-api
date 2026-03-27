namespace InvoiceImporter.SharedKernel.Extensions;

public static class ValidatorExtensions
{
    public static IRuleBuilderOptions<T, TCollection> ListNotEmpty<T, TCollection>(this IRuleBuilder<T, TCollection> ruleBuilder)
        where TCollection : ICollection
    {
        return ruleBuilder.Must(list => list.Count > 0);
    }
}
