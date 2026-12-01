using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Application.Payments.Abstractions.Acquiring;
using PaymentGateway.Infrastructure.Acquiring;
using PaymentGateway.Infrastructure.Persistence.Common;
using PaymentGateway.Infrastructure.Persistence.Idempotency;
using PaymentGateway.Infrastructure.Persistence.Payments;

namespace PaymentGateway.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IPaymentRepository, PaymentRepository>();
        services.AddSingleton<IIdempotencyRecordRepository, IdempotencyRecordRepository>();
        services.AddSingleton<ICurrentMerchant, CurrentMerchant>();
        services.AddSingleton<PaymentPersistenceMapper>();
        services.AddSingleton<IdempotencyPersistenceMapper>();

        services.AddScoped<IAcquirerClient, AcquirerClient>();

        services.AddHttpClient<IAcquirerClient, AcquirerClient>(
            client =>
            {
                client.BaseAddress = new Uri("http://localhost:8080");
                client.Timeout = TimeSpan.FromSeconds(10);
            });

        return services;
    }
}
