using Microsoft.CodeAnalysis;

namespace Plugboard.CodeAnalysis;

public static class IncrementalValuesProviderExtensions
{
    extension<T>(IncrementalValuesProvider<T?> source) where T : class
    {
        public IncrementalValuesProvider<T> WhereNotNull() =>
            source.Where(static item => item is not null).Select(static (item, _) => item!);
    }
}
