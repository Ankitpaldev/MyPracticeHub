using MyPracticeHub.Helpers;
using MyPracticeHub.Models.DTOs.Ecommerce;
using MyPracticeHub.Models.Entities;
using MyPracticeHub.Models.Enums;
using MyPracticeHub.Repositories.Implementations;
using MyPracticeHub.Services.Implementations;
using MyPracticeHub.Tests.Helpers;
using MyPracticeHub.Validators;

namespace MyPracticeHub.Tests.Unit;

public sealed class EcommerceServiceTests
{
    private static async Task<(ApplicationUser User1, ApplicationUser User2, Product ActiveProduct, Product CheapProduct)>
        SeedStoreDataAsync(MyPracticeHub.Data.ApplicationDbContext context)
    {
        var (user1, user2, _, _) = await TestDbContextFactory.SeedBasicDataAsync(context);

        var cat = new ProductCategory { Id = 1, Name = "Peripherals", Slug = "peripherals", IsActive = true };
        var p1 = new Product
        {
            ProductId = 1,
            ProductName = "Pro Mechanical Keyboard",
            Description = "Tactile keyboard",
            CategoryId = 1,
            SKU = "SKU-KB-1",
            Price = 150m,
            DiscountPrice = 120m,
            StockQuantity = 10,
            IsActive = true
        };
        var p2 = new Product
        {
            ProductId = 2,
            ProductName = "USB-C Cable",
            Description = "Braided cable",
            CategoryId = 1,
            SKU = "SKU-CB-2",
            Price = 20m,
            DiscountPrice = null,
            StockQuantity = 5,
            IsActive = true
        };

        await context.ProductCategories.AddAsync(cat);
        await context.Products.AddRangeAsync(p1, p2);
        await context.SaveChangesAsync();

        return (user1, user2, p1, p2);
    }

    [Fact]
    public void ProductValidator_Rejects_DiscountGreaterOrEqualToPrice()
    {
        var validator = new CreateProductDtoValidator();
        var result = validator.Validate(new CreateProductDto
        {
            ProductName = "Invalid Discount Item",
            Description = "Description of item",
            CategoryId = 1,
            SKU = "SKU-1",
            Price = 50m,
            DiscountPrice = 55m,
            StockQuantity = 5
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductDto.DiscountPrice));
    }

    [Fact]
    public async Task CartAndCheckout_Scenario1_DeductsStockAndEnforcesIdempotency()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, _, p1, _) = await SeedStoreDataAsync(context);

        var cartService = new CartService(new CartRepository(context), new ProductRepository(context));
        var checkoutService = new CheckoutService(context, new CartRepository(context), cartService, new OrderRepository(context));

        // Exceeding stock must throw ConflictException
        await Assert.ThrowsAsync<ConflictException>(() =>
            cartService.AddItemAsync(user1.Id, null, new AddToCartDto { ProductId = p1.ProductId, Quantity = 99 }));

        var cart = await cartService.AddItemAsync(user1.Id, null, new AddToCartDto { ProductId = p1.ProductId, Quantity = 2 });
        Assert.Equal(300.00m, cart.SubTotal);
        Assert.Equal(60.00m, cart.DiscountAmount);
        Assert.Equal(0m, cart.ShippingAmount); // Free shipping >= $100
        Assert.Equal(19.20m, cart.TaxAmount);   // 8% of $240
        Assert.Equal(259.20m, cart.GrandTotal);

        var checkoutReq = new CheckoutRequestDto
        {
            FullName = "Developer One",
            Email = "user1@test.dev",
            PhoneNumber = "+1 555-123-4567",
            AddressLine1 = "100 Main St",
            City = "Seattle",
            State = "WA",
            PostalCode = "98101",
            Country = "United States",
            PaymentMethod = PaymentMethod.SimulatedOnline,
            SimulatePaymentFailure = false,
            IdempotencyKey = "idem-key-1"
        };

        var order = await checkoutService.PlaceOrderAsync(user1.Id, null, checkoutReq);
        Assert.Equal(OrderStatus.Confirmed, order.OrderStatus);
        Assert.Equal(PaymentStatus.Successful, order.PaymentStatus);
        Assert.Equal(259.20m, order.TotalAmount);
        Assert.Equal(8, (await context.Products.FindAsync(p1.ProductId))!.StockQuantity);

        // Duplicate checkout with same IdempotencyKey must return existing order without second stock deduction
        var duplicate = await checkoutService.PlaceOrderAsync(user1.Id, null, checkoutReq);
        Assert.Equal(order.OrderId, duplicate.OrderId);
        Assert.Equal(8, (await context.Products.FindAsync(p1.ProductId))!.StockQuantity);
    }

    [Fact]
    public async Task Checkout_Scenario2And3_FailedPaymentPreservesStock_AndCancellationRestoresStock()
    {
        await using var context = TestDbContextFactory.CreateInMemoryContext();
        var (user1, user2, p1, _) = await SeedStoreDataAsync(context);

        var cartService = new CartService(new CartRepository(context), new ProductRepository(context));
        var checkoutService = new CheckoutService(context, new CartRepository(context), cartService, new OrderRepository(context));
        var paymentService = new PaymentService(context, new OrderRepository(context));
        var orderService = new OrderService(context, new OrderRepository(context));

        await cartService.AddItemAsync(user1.Id, null, new AddToCartDto { ProductId = p1.ProductId, Quantity = 3 });

        // Scenario 2: Simulated failure keeps stock at 10
        var failedOrder = await checkoutService.PlaceOrderAsync(user1.Id, null, new CheckoutRequestDto
        {
            FullName = "Developer One",
            Email = "user1@test.dev",
            PhoneNumber = "+1 555-123-4567",
            AddressLine1 = "100 Main St",
            City = "Seattle",
            State = "WA",
            PostalCode = "98101",
            Country = "United States",
            PaymentMethod = PaymentMethod.SimulatedOnline,
            SimulatePaymentFailure = true
        });

        Assert.Equal(OrderStatus.Pending, failedOrder.OrderStatus);
        Assert.Equal(PaymentStatus.Failed, failedOrder.PaymentStatus);
        Assert.Equal(10, (await context.Products.FindAsync(p1.ProductId))!.StockQuantity);

        // Retry payment succeeds -> stock deducted to 7
        var txn = await paymentService.InitiatePaymentAsync(new InitiatePaymentDto
        {
            OrderId = failedOrder.OrderId,
            SimulateSuccess = true
        }, user1.Id, isAdmin: false);
        Assert.Equal(PaymentStatus.Successful, txn.PaymentStatus);
        Assert.Equal(7, (await context.Products.FindAsync(p1.ProductId))!.StockQuantity);

        // Unauthorized user cannot access or cancel user1's order
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            orderService.GetByIdAsync(failedOrder.OrderId, user2.Id, isAdmin: false));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            orderService.CancelOrderAsync(failedOrder.OrderId, user2.Id, isAdmin: false));

        // Scenario 3: Customer cancels order -> stock restored to 10 & payment refunded
        var cancelled = await orderService.CancelOrderAsync(failedOrder.OrderId, user1.Id, isAdmin: false);
        Assert.Equal(OrderStatus.Cancelled, cancelled.OrderStatus);
        Assert.Equal(PaymentStatus.Refunded, cancelled.PaymentStatus);
        Assert.Equal(10, (await context.Products.FindAsync(p1.ProductId))!.StockQuantity);
    }
}
