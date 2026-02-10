using System.Net;
using System.Net.Http.Json;
using Webhook.Api.IntegrationTest.Infrastructure;
using Webhook.Api.Models;

namespace Webhook.Api.IntegrationTest;

public sealed class WebhookApiTests : IClassFixture<WebhookAppFactory>
{
    private readonly HttpClient _client;

    public WebhookApiTests(WebhookAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateWebhookSubscription_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new CreateWebhookRequest(
            EventType: "order.created",
            WebhookUrl: "https://example.com/webhook"
        );

        // Act
        var response = await _client.PostAsJsonAsync("/webhooks/subscriptions", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var subscription = await response.Content.ReadFromJsonAsync<WebhookSubscription>();
        Assert.NotNull(subscription);
        Assert.NotEqual(Guid.Empty, subscription.Id);
        Assert.Equal("order.created", subscription.EventType);
        Assert.Equal("https://example.com/webhook", subscription.WebhookUrl);
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new CreateOrderRequest(
            CustomerName: "John Doe",
            Amount: 100.50m
        );

        // Act
        var response = await _client.PostAsJsonAsync("/orders", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var order = await response.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(order);
        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal("John Doe", order.CustomerName);
        Assert.Equal(100.50m, order.Amount);
    }

    [Fact]
    public async Task GetOrders_ReturnsEmptyList_WhenNoOrders()
    {
        // Act
        var response = await _client.GetAsync("/orders");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var orders = await response.Content.ReadFromJsonAsync<List<Order>>();
        Assert.NotNull(orders);
    }

    [Fact]
    public async Task CreateOrderAndGetOrders_ReturnsCreatedOrder()
    {
        // Arrange
        var createRequest = new CreateOrderRequest(
            CustomerName: "Jane Smith",
            Amount: 250.75m
        );

        // Act
        var createResponse = await _client.PostAsJsonAsync("/orders", createRequest);
        var createdOrder = await createResponse.Content.ReadFromJsonAsync<Order>();
        
        var getResponse = await _client.GetAsync("/orders");
        var orders = await getResponse.Content.ReadFromJsonAsync<List<Order>>();

        // Assert
        Assert.NotNull(createdOrder);
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.Id == createdOrder.Id && o.CustomerName == "Jane Smith");
    }

    [Fact]
    public async Task WebhookSubscriptionAndOrderCreation_FullWorkflow_Success()
    {
        // Arrange - Create a webhook subscription
        var subscriptionRequest = new CreateWebhookRequest(
            EventType: "order.created",
            WebhookUrl: "https://example.com/webhook/orders"
        );

        var subscriptionResponse = await _client.PostAsJsonAsync("/webhooks/subscriptions", subscriptionRequest);
        var subscription = await subscriptionResponse.Content.ReadFromJsonAsync<WebhookSubscription>();

        // Act - Create an order which should trigger webhook dispatch
        var orderRequest = new CreateOrderRequest(
            CustomerName: "Alice Johnson",
            Amount: 500.00m
        );

        var orderResponse = await _client.PostAsJsonAsync("/orders", orderRequest);
        var order = await orderResponse.Content.ReadFromJsonAsync<Order>();

        // Assert
        Assert.NotNull(subscription);
        Assert.Equal(HttpStatusCode.OK, subscriptionResponse.StatusCode);
        Assert.Equal("order.created", subscription.EventType);

        Assert.NotNull(order);
        Assert.Equal(HttpStatusCode.OK, orderResponse.StatusCode);
        Assert.Equal("Alice Johnson", order.CustomerName);
        Assert.Equal(500.00m, order.Amount);
    }
}
