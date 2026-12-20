# DailyMart

DailyMart is an ASP.NET Core MVC grocery e-commerce web application. Customers can browse fresh groceries, search and filter products, manage a basket and wishlist, create a weekly grocery list, add recipe-bundle ingredients, select a delivery date and time slot, place Cash on Delivery orders, track orders, receive notifications, and review delivered products.

The admin can manage products, categories, grocery stock, expiry warnings, orders, customers, reviews, notifications, and sales reports.

## Features

### Customer Features

- Guest browsing for home, shop, categories, recipes, and product details
- Customer registration, login, and logout
- Admin and Customer role-based authorization
- Product search by name, SKU, brand, and category
- Category, price, deal, fresh, organic, local, and stock filters
- Product sorting and pagination
- Product details with unit, pack size, expiry, storage, and nutrition information
- Basket with quantity, substitution preference, and packing note
- Free-delivery progress bar
- Wishlist with priority and sale-alert preference
- Weekly grocery list
- Recipe bundles and add-all-ingredients feature
- Buy Now direct checkout
- Saved delivery addresses
- Delivery date and Morning, Afternoon, Evening, or Night slot selection
- Cash on Delivery checkout
- Order history, tracking, and cancellation
- Database notifications with navbar bell
- Product and freshness reviews after delivery
- Profile editing with Choose File profile-picture upload
- Address create, edit, delete, and set-default features
- Change password with show/hide password icons

### Admin Features

- Admin dashboard with customers, products, categories, orders, and sales statistics
- Low-stock warnings
- Near-expiry product warnings
- Product create, edit, deactivate, and delete
- Product image upload
- Category create, edit, and delete
- Category image upload
- Order search, filtering, and status management
- Customer search and lock/unlock
- Review approval and deletion
- Product-wise sales report
- Category-wise sales report
- Order-status report
- New-order notifications

## Technology Stack

- ASP.NET Core MVC 10
- C#
- HTML5
- CSS3
- JavaScript
- Bootstrap
- Bootstrap Icons
- Microsoft SQL Server
- Entity Framework Core
- EF Core Code-First migrations
- ASP.NET Core Identity
- xUnit automated tests
- Docker and Docker Compose
- Git and GitHub
- GitHub Actions CI/CD

## Project Structure

```text
DailyMart
├── Areas
│   └── Identity
├── Controllers
├── Data
├── Migrations
├── Models
├── Services
├── ViewComponents
├── ViewModels
├── Views
├── wwwroot
├── docs
│   ├── er-diagram.md
│   ├── database-design.md
│   └── testing-report.md
├── DailyMart.Tests
├── Dockerfile
├── docker-compose.yml
└── .github
    └── workflows
        └── ci-cd.yml