using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MyPracticeHub.Models.DTOs.Auth;
using MyPracticeHub.Models.DTOs.Common;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Enums;

namespace MyPracticeHub.Tests.Integration;

[Collection("IntegrationTests")]
public sealed class EcommerceIntegrationTests
{
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public EcommerceIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> GetJwtTokenAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto { Email = email, Password = password });
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>(JsonOptions);
        return auth!.Data!.Token;
    }

    [Fact]
    public async Task StorefrontAndStaticAssets_LoadSuccessfully()
    {
        var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Shop")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Shop/Details/1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Cart")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/css/ecommerce.css")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/ecommerce-common.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/shop.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/cart.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/checkout.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/orders.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/js/admin-ecommerce.js")).StatusCode);
    }

    [Fact]
    public async Task CompleteEcommerceWorkflow_CheckoutPaymentCancellationAndAdminRoleProtection()
    {
        var userClient = _factory.CreateClient();
        var adminClient = _factory.CreateClient();

        var userToken = await GetJwtTokenAsync(userClient, "developer@practicehub.dev", "User@123");
        var adminToken = await GetJwtTokenAsync(adminClient, "admin@practicehub.dev", "Admin@123");

        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Non-admin must receive 403 Forbidden on Admin Product Create & Order Status Update
        var forbiddenProd = await userClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = "Unauthorized Product",
            Description = "Should be rejected for normal user",
            CategoryId = 1,
            SKU = $"UNAUTH-{Guid.NewGuid():N}"[..16],
            Price = 50m,
            StockQuantity = 5
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenProd.StatusCode);

        // Admin creates a dedicated test product with StockQuantity = 5
        var createProdResp = await adminClient.PostAsJsonAsync("/api/products", new CreateProductDto
        {
            ProductName = "Integration Test Mechanical Switch Pack",
            Description = "Test product for order, inventory, and payment integration tests.",
            CategoryId = 1,
            SKU = $"IT-{Guid.NewGuid():N}"[..16],
            Price = 80m,
            DiscountPrice = 60m,
            StockQuantity = 5,
            IsActive = true
        });
        Assert.Equal(HttpStatusCode.Created, createProdResp.StatusCode);
        var product = (await createProdResp.Content.ReadFromJsonAsync<ApiResponse<ProductDto>>(JsonOptions))!.Data!;

        try
        {
            // Invalid product ID & invalid quantity checks
            Assert.Equal(HttpStatusCode.NotFound, (await userClient.GetAsync("/api/products/999999")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await userClient.PostAsJsonAsync("/api/cart/items", new AddToCartDto { ProductId = product.ProductId, Quantity = 0 })).StatusCode);

            // Insufficient stock check
            var overStockResp = await userClient.PostAsJsonAsync("/api/cart/items", new AddToCartDto { ProductId = product.ProductId, Quantity = 10 });
            Assert.Equal(HttpStatusCode.Conflict, overStockResp.StatusCode);

            // Clear any pre-existing cart items then add 2 units
            await userClient.DeleteAsync("/api/cart");
            var addResp = await userClient.PostAsJsonAsync("/api/cart/items", new AddToCartDto { ProductId = product.ProductId, Quantity = 2 });
            Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);

            // Scenario 2: Failed Simulated Payment -> stock must remain 5
            var failedOrderResp = await userClient.PostAsJsonAsync("/api/checkout", new CheckoutRequestDto
            {
                FullName = "Ankit Pal",
                Email = "developer@practicehub.dev",
                PhoneNumber = "+1 555-010-2020",
                AddressLine1 = "123 Dev Way",
                City = "Seattle",
                State = "WA",
                PostalCode = "98101",
                Country = "United States",
                PaymentMethod = PaymentMethod.SimulatedOnline,
                SimulatePaymentFailure = true
            });
            Assert.Equal(HttpStatusCode.Created, failedOrderResp.StatusCode);
            var failedOrder = (await failedOrderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(JsonOptions))!.Data!;
            Assert.Equal(PaymentStatus.Failed, failedOrder.PaymentStatus);

            var afterFailProd = (await (await userClient.GetAsync($"/api/products/{product.ProductId}")).Content.ReadFromJsonAsync<ApiResponse<ProductDto>>(JsonOptions))!.Data!;
            Assert.Equal(5, afterFailProd.StockQuantity);

            // Retry payment succeeds -> stock drops to 3
            var retryResp = await userClient.PostAsJsonAsync("/api/payments/initiate", new InitiatePaymentDto
            {
                OrderId = failedOrder.OrderId,
                SimulateSuccess = true
            });
            Assert.Equal(HttpStatusCode.OK, retryResp.StatusCode);

            var afterPayProd = (await (await userClient.GetAsync($"/api/products/{product.ProductId}")).Content.ReadFromJsonAsync<ApiResponse<ProductDto>>(JsonOptions))!.Data!;
            Assert.Equal(3, afterPayProd.StockQuantity);

            // Scenario 4: Admin updates status to Processing -> customer sees Processing
            var statusResp = await adminClient.PutAsJsonAsync($"/api/orders/{failedOrder.OrderId}/status", new UpdateOrderStatusDto
            {
                OrderStatus = OrderStatus.Processing
            });
            Assert.Equal(HttpStatusCode.OK, statusResp.StatusCode);

            var customerView = (await (await userClient.GetAsync($"/api/orders/{failedOrder.OrderId}")).Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(JsonOptions))!.Data!;
            Assert.Equal(OrderStatus.Processing, customerView.OrderStatus);

            // Scenario 3: Customer cancels order -> stock restored to 5 and payment refunded
            var cancelResp = await userClient.PostAsync($"/api/orders/{failedOrder.OrderId}/cancel", null);
            Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
            var cancelledOrder = (await cancelResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailDto>>(JsonOptions))!.Data!;
            Assert.Equal(OrderStatus.Cancelled, cancelledOrder.OrderStatus);
            Assert.Equal(PaymentStatus.Refunded, cancelledOrder.PaymentStatus);

            var afterCancelProd = (await (await userClient.GetAsync($"/api/products/{product.ProductId}")).Content.ReadFromJsonAsync<ApiResponse<ProductDto>>(JsonOptions))!.Data!;
            Assert.Equal(5, afterCancelProd.StockQuantity);

            // Admin Dashboard endpoint succeeds for Admin and returns 403 for User
            Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/api/orders/admin/dashboard")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await userClient.GetAsync("/api/orders/admin/dashboard")).StatusCode);
        }
        finally
        {
            // Deactivate test product (since it has order references, hard delete returns 409)
            await adminClient.PutAsJsonAsync($"/api/products/{product.ProductId}", new UpdateProductDto
            {
                ProductName = product.ProductName,
                Description = product.Description,
                CategoryId = product.CategoryId,
                SKU = product.SKU,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                StockQuantity = product.StockQuantity,
                ImageUrl = product.ImageUrl,
                IsActive = false
            });
        }
    }
}
