using DailyMart.Models;

namespace DailyMart.Tests;

public class DailyMartLogicTests
{
    [Fact]
    public void SellingPrice_UsesDiscountPrice_WhenDiscountExists()
    {
        var product = new Product
        {
            Price = 500,
            DiscountPrice = 399
        };

        Assert.Equal(399, product.SellingPrice);
    }

    [Fact]
    public void SellingPrice_UsesRegularPrice_WhenDiscountDoesNotExist()
    {
        var product = new Product
        {
            Price = 500,
            DiscountPrice = null
        };

        Assert.Equal(500, product.SellingPrice);
    }

    [Fact]
    public void IsInStock_ReturnsTrue_WhenStockIsAvailable()
    {
        var product = new Product
        {
            StockQuantity = 10
        };

        Assert.True(product.IsInStock);
    }

    [Fact]
    public void IsInStock_ReturnsFalse_WhenStockIsZero()
    {
        var product = new Product
        {
            StockQuantity = 0
        };

        Assert.False(product.IsInStock);
    }

    [Fact]
    public void IsExpired_ReturnsTrue_WhenExpiryDateHasPassed()
    {
        var product = new Product
        {
            ExpiryDate = DateTime.Today.AddDays(-1)
        };

        Assert.True(product.IsExpired);
    }

    [Fact]
    public void IsNearExpiry_ReturnsTrue_WhenExpiryIsWithinThreeDays()
    {
        var product = new Product
        {
            ExpiryDate = DateTime.Today.AddDays(2)
        };

        Assert.True(product.IsNearExpiry);
    }

    [Fact]
    public void CartSubtotal_AddsAllCartItemTotals()
    {
        var cart = new Cart();

        cart.Items.Add(new CartItem
        {
            Quantity = 2,
            UnitPrice = 250
        });

        cart.Items.Add(new CartItem
        {
            Quantity = 3,
            UnitPrice = 100
        });

        Assert.Equal(800, cart.Subtotal);
    }

    [Fact]
    public void CartTotalQuantity_AddsAllItemQuantities()
    {
        var cart = new Cart();

        cart.Items.Add(new CartItem { Quantity = 2 });
        cart.Items.Add(new CartItem { Quantity = 3 });

        Assert.Equal(5, cart.TotalQuantity);
    }

    [Fact]
    public void CartItemLineTotal_MultipliesQuantityAndUnitPrice()
    {
        var item = new CartItem
        {
            Quantity = 4,
            UnitPrice = 150
        };

        Assert.Equal(600, item.LineTotal);
    }

    [Fact]
    public void OrderItemLineTotal_MultipliesQuantityAndUnitPrice()
    {
        var item = new OrderItem
        {
            Quantity = 3,
            UnitPrice = 275
        };

        Assert.Equal(825, item.LineTotal);
    }

    [Fact]
    public void RecipeBundleTotalPrice_AddsIngredientTotals()
    {
        var bundle = new RecipeBundle();

        bundle.Items.Add(new RecipeBundleItem
        {
            Quantity = 2,
            Product = new Product
            {
                Price = 200,
                DiscountPrice = 180
            }
        });

        bundle.Items.Add(new RecipeBundleItem
        {
            Quantity = 1,
            Product = new Product
            {
                Price = 350,
                DiscountPrice = null
            }
        });

        Assert.Equal(710, bundle.TotalPrice);
    }

    [Fact]
    public void EmptyCart_HasZeroSubtotalAndQuantity()
    {
        var cart = new Cart();

        Assert.Equal(0, cart.Subtotal);
        Assert.Equal(0, cart.TotalQuantity);
    }
}