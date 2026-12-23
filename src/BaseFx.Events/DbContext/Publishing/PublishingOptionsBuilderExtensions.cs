using Microsoft.EntityFrameworkCore;

namespace BaseFx.Events;

internal static class PublishingOptionsBuilderExtensions
{
    internal static DbContextOptionsBuilder AddEventPublishing(this DbContextOptionsBuilder builder, PublishingContextInterceptor saves,
        PublishingTransactionInterceptor transactions) =>
        builder.AddInterceptors(saves, transactions);
}