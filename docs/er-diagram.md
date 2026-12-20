# DailyMart ER Diagram

```mermaid
erDiagram
    APPLICATION_USER ||--o| CUSTOMER_PROFILE : has
    APPLICATION_USER ||--o{ ADDRESS : owns
    APPLICATION_USER ||--o| CART : owns
    APPLICATION_USER ||--o{ WISHLIST_ITEM : saves
    APPLICATION_USER ||--o{ WEEKLY_GROCERY_LIST : creates
    APPLICATION_USER ||--o{ ORDER : places
    APPLICATION_USER ||--o{ REVIEW : writes
    APPLICATION_USER ||--o{ NOTIFICATION : receives

    CATEGORY ||--o{ PRODUCT : contains

    CART ||--o{ CART_ITEM : contains
    PRODUCT ||--o{ CART_ITEM : selected_in

    PRODUCT ||--o{ WISHLIST_ITEM : saved_in

    WEEKLY_GROCERY_LIST ||--o{ WEEKLY_GROCERY_LIST_ITEM : contains
    PRODUCT ||--o{ WEEKLY_GROCERY_LIST_ITEM : listed_in

    ADDRESS ||--o{ ORDER : used_for
    ORDER ||--o{ ORDER_ITEM : contains
    PRODUCT ||--o{ ORDER_ITEM : ordered_as
    ORDER ||--|| PAYMENT : has

    PRODUCT ||--o{ REVIEW : receives

    RECIPE_BUNDLE ||--o{ RECIPE_BUNDLE_ITEM : contains
    PRODUCT ||--o{ RECIPE_BUNDLE_ITEM : ingredient_in

    APPLICATION_USER {
        string Id PK
        string FullName
        string Email UK
        string PhoneNumber
        string PasswordHash
        datetime CreatedAt
    }

    CUSTOMER_PROFILE {
        int Id PK
        string UserId FK, UK
        string AlternatePhone
        datetime DateOfBirth
        string Gender
        string ProfileImageUrl
        int HouseholdSize
        string DietaryPreference
        int PreferredDeliverySlot
        boolean WantsFreshDealAlerts
        datetime CreatedAt
        datetime UpdatedAt
    }

    ADDRESS {
        int Id PK
        string UserId FK
        string FullName
        string Phone
        string AddressLine1
        string AddressLine2
        string Area
        string Landmark
        string City
        string Province
        string PostalCode
        string Country
        string DeliveryInstructions
        boolean IsDefault
        datetime CreatedAt
    }

    CATEGORY {
        int Id PK
        string Name
        string Slug UK
        string Description
        string ImageUrl
        string IconClass
        string ThemeColor
        int DisplayOrder
        boolean IsActive
    }

    PRODUCT {
        int Id PK
        string Sku UK
        string Name
        string Slug UK
        string Brand
        string ShortDescription
        string Description
        decimal Price
        decimal DiscountPrice
        int StockQuantity
        string ImageUrl
        int Unit
        decimal UnitValue
        string PackSize
        int Freshness
        datetime ExpiryDate
        string StorageInstructions
        string NutritionInformation
        boolean IsOrganic
        boolean IsLocal
        boolean IsDailyDeal
        datetime DealEndsAt
        int MinimumOrderQuantity
        int MaximumOrderQuantity
        boolean IsActive
        boolean IsFeatured
        datetime CreatedAt
        datetime UpdatedAt
        int CategoryId FK
    }

    CART {
        int Id PK
        string UserId FK, UK
        datetime CreatedAt
        datetime UpdatedAt
    }

    CART_ITEM {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
        int SubstitutionPreference
        string CustomerNote
        datetime AddedAt
    }

    WISHLIST_ITEM {
        int Id PK
        string UserId FK
        int ProductId FK
        int Priority
        boolean NotifyWhenOnSale
        datetime AddedAt
    }

    WEEKLY_GROCERY_LIST {
        int Id PK
        string UserId FK
        string Name
        string PreferredShoppingDay
        boolean IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    WEEKLY_GROCERY_LIST_ITEM {
        int Id PK
        int WeeklyGroceryListId FK
        int ProductId FK
        int Quantity
        string Note
        datetime AddedAt
    }

    ORDER {
        int Id PK
        string OrderNumber UK
        string UserId FK
        int AddressId FK
        string CustomerName
        string Phone
        string CustomerPhone
        string DeliveryAddress
        string DeliveryAddressLine1
        string DeliveryAddressLine2
        string Area
        string Landmark
        string City
        string Province
        string PostalCode
        datetime DeliveryDate
        int DeliverySlot
        decimal Subtotal
        decimal DeliveryFee
        decimal PackingFee
        decimal Discount
        decimal TotalAmount
        int Status
        string CustomerNotes
        string DeliveryInstructions
        datetime PlacedAt
        datetime UpdatedAt
        datetime PackedAt
        datetime DeliveredAt
        datetime CancelledAt
    }

    ORDER_ITEM {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductSku
        string ProductName
        string ProductImageUrl
        string UnitLabel
        decimal UnitPrice
        int Quantity
        int SubstitutionPreference
        string CustomerNote
    }

    PAYMENT {
        int Id PK
        int OrderId FK, UK
        int Method
        int Status
        decimal Amount
        string TransactionReference
        datetime PaidAt
        datetime CreatedAt
        datetime UpdatedAt
    }

    REVIEW {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating
        int FreshnessRating
        string Title
        string Comment
        boolean IsApproved
        datetime CreatedAt
        datetime UpdatedAt
    }

    RECIPE_BUNDLE {
        int Id PK
        string Name
        string Slug UK
        string Description
        string ImageUrl
        int Servings
        int PreparationMinutes
        boolean IsActive
        boolean IsFeatured
        datetime CreatedAt
        datetime UpdatedAt
    }

    RECIPE_BUNDLE_ITEM {
        int Id PK
        int RecipeBundleId FK
        int ProductId FK
        int Quantity
        string IngredientNote
    }

    NOTIFICATION {
        int Id PK
        string UserId FK
        int Type
        string Title
        string Message
        string LinkUrl
        boolean IsRead
        datetime CreatedAt
        datetime ReadAt
    }
```

## Relationship Summary

- One user has one customer profile.
- One user can save many delivery addresses.
- One user has one active cart.
- One cart contains many cart items.
- One category contains many products.
- One product can appear in many carts, wishlists, weekly lists, orders, reviews, and recipe bundles.
- One user can create weekly grocery lists.
- One weekly grocery list contains many grocery list items.
- One user can place many orders.
- One saved address can be used for many orders.
- One order contains many order items.
- One order has exactly one payment record.
- One recipe bundle contains many recipe bundle items.
- One user can receive many notifications.
- One user can write many reviews, but only one review per product.