# DailyMart Database Design

## Database

- Database name: `DailyMartDb`
- Database system: Microsoft SQL Server
- ORM: Entity Framework Core
- Approach: Code-First with EF Core migrations

## Main Tables

| Table | Purpose |
|---|---|
| AspNetUsers | Stores admin and customer accounts |
| AspNetRoles | Stores Admin and Customer roles |
| AspNetUserRoles | Connects users with roles |
| CustomerProfiles | Stores grocery preferences and profile picture |
| Addresses | Stores customer delivery addresses |
| Categories | Stores grocery categories |
| Products | Stores grocery products, prices, stock, units, freshness, and expiry |
| Carts | Stores one active basket for each customer |
| CartItems | Stores products selected in a basket |
| WishlistItems | Stores products saved by customers |
| WeeklyGroceryLists | Stores reusable weekly grocery lists |
| WeeklyGroceryListItems | Stores products inside weekly lists |
| Orders | Stores order, delivery slot, address snapshot, and totals |
| OrderItems | Stores purchased product snapshots |
| Payments | Stores Cash on Delivery payment status |
| Reviews | Stores product and freshness ratings |
| RecipeBundles | Stores recipe ingredient bundles |
| RecipeBundleItems | Connects recipe bundles with products |
| Notifications | Stores customer and admin notifications |

## Primary Keys

- `AspNetUsers.Id`
- `CustomerProfiles.Id`
- `Addresses.Id`
- `Categories.Id`
- `Products.Id`
- `Carts.Id`
- `CartItems.Id`
- `WishlistItems.Id`
- `WeeklyGroceryLists.Id`
- `WeeklyGroceryListItems.Id`
- `Orders.Id`
- `OrderItems.Id`
- `Payments.Id`
- `Reviews.Id`
- `RecipeBundles.Id`
- `RecipeBundleItems.Id`
- `Notifications.Id`

## Foreign Keys

- `CustomerProfiles.UserId` references `AspNetUsers.Id`
- `Addresses.UserId` references `AspNetUsers.Id`
- `Products.CategoryId` references `Categories.Id`
- `Carts.UserId` references `AspNetUsers.Id`
- `CartItems.CartId` references `Carts.Id`
- `CartItems.ProductId` references `Products.Id`
- `WishlistItems.UserId` references `AspNetUsers.Id`
- `WishlistItems.ProductId` references `Products.Id`
- `WeeklyGroceryLists.UserId` references `AspNetUsers.Id`
- `WeeklyGroceryListItems.WeeklyGroceryListId` references `WeeklyGroceryLists.Id`
- `WeeklyGroceryListItems.ProductId` references `Products.Id`
- `Orders.UserId` references `AspNetUsers.Id`
- `Orders.AddressId` references `Addresses.Id`
- `OrderItems.OrderId` references `Orders.Id`
- `OrderItems.ProductId` references `Products.Id`
- `Payments.OrderId` references `Orders.Id`
- `Reviews.ProductId` references `Products.Id`
- `Reviews.UserId` references `AspNetUsers.Id`
- `RecipeBundleItems.RecipeBundleId` references `RecipeBundles.Id`
- `RecipeBundleItems.ProductId` references `Products.Id`
- `Notifications.UserId` references `AspNetUsers.Id`

## Unique Constraints

- Category slug must be unique.
- Product SKU must be unique.
- Product slug must be unique.
- Each user can have only one customer profile.
- Each user can have only one cart.
- A product can appear only once in the same cart.
- A product can appear only once in the same customer's wishlist.
- A product can appear only once in the same weekly grocery list.
- Order number must be unique.
- Each order can have only one payment record.
- A customer can review the same product only once.
- Recipe bundle slug must be unique.
- A product can appear only once in the same recipe bundle.

## Integrity Rules

- Product price cannot be negative.
- Discount price must be lower than the regular price.
- Stock quantity cannot be negative.
- Expired products cannot be added to the basket or ordered.
- Ordered quantity cannot exceed available stock.
- Minimum and maximum product quantities are validated.
- Review rating must be between 1 and 5.
- Freshness rating must be between 1 and 5.
- Only customers with a delivered order can review a purchased product.
- Reviews require admin approval before they are displayed.
- Order items store product name, SKU, image, unit, and price snapshots so old orders remain correct if product details change later.
- Stock is reduced when an order is placed.
- Stock is restored when an eligible order is cancelled.
- Cash on Delivery payment becomes Paid when the order is delivered.
- Only one address can be marked as the customer's default address.
- A category cannot be deleted while products belong to it.
- A product with order history is deactivated instead of being permanently deleted.
- Notifications are stored separately for each user and can be marked as read.

## Normalization

The database is normalized to reduce duplicate data:

- Category information is stored once in `Categories`.
- Product information is stored once in `Products`.
- Customer account information is stored in `AspNetUsers`.
- Grocery preferences are stored separately in `CustomerProfiles`.
- Delivery addresses are stored separately in `Addresses`.
- Cart and weekly-list items use foreign keys instead of repeating product details.
- Recipe ingredients use `RecipeBundleItems` to connect bundles and products.
- Order items intentionally store snapshots because invoices and order history must not change when current product information changes.