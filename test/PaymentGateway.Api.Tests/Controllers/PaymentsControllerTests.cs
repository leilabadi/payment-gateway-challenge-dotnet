using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Features.Payments.GetPayment;
using PaymentGateway.Api.Features.Payments.ProcessPayment;
using PaymentGateway.Application;
using PaymentGateway.Application.Payments.Abstractions;
using PaymentGateway.Domain.Payments.Enums;
using PaymentGateway.Infrastructure;

namespace PaymentGateway.Api.Tests.Controllers;

public class PaymentsControllerTests
{
    private readonly Random _random = new();

    [Fact]
    public async Task RetrievesAPaymentSuccessfully()
    {
        // Arrange
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder => builder.ConfigureServices(s => ((ServiceCollection)s).AddApplication().AddInfrastructure()));

        using var scope = webApplicationFactory.Services.CreateScope();
        var paymentRepository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();
        var currentMerchant = scope.ServiceProvider.GetRequiredService<ICurrentMerchant>();

        var payment = new PaymentDto
        (
            PaymentReference: Guid.NewGuid(),
            MerchantId: currentMerchant.GetMerchantId(),
            MerchantReference: "some-reference",
            Status: PaymentStatus.Authorized,
            ExpiryYear: _random.Next(2023, 2030),
            ExpiryMonth: _random.Next(1, 12),
            Amount: _random.Next(1, 10000),
            CardNumberLastFour: _random.Next(1111, 9999).ToString(),
            Currency: "GBP"
        );

        await paymentRepository.AddAsync(payment, TestContext.Current.CancellationToken);

        var client = webApplicationFactory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/Payments/{payment.PaymentReference}", TestContext.Current.CancellationToken);
        var paymentResponse = await response.Content.ReadFromJsonAsync<GetPaymentResponse>(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(paymentResponse);
    }

    [Fact]
    public async Task Returns400ForInvalidPaymentRequest()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder => builder.ConfigureServices(s => ((ServiceCollection)s).AddApplication().AddInfrastructure()));

        var client = webApplicationFactory.CreateClient();
        var request = CreatInvalidRequest();

        var response = await client.PostAsJsonAsync("/api/Payments", request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns404IfPaymentNotFound()
    {
        // Arrange
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/Payments/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static PostPaymentRequest CreatInvalidRequest()
    {
        return new PostPaymentRequest
        (
            IdempotencyKey: Guid.NewGuid(),
            CardNumber: "123", // Invalid card number
            ExpiryMonth: DateTime.UtcNow.Month,
            ExpiryYear: DateTime.UtcNow.Year + 2,
            Currency: "GBP",
            Amount: 100,
            Cvv: "123"
        );
    }
}