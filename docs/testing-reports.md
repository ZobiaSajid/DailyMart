# DailyMart Testing Report

## Testing Summary

DailyMart was tested using automated unit tests and manual functional testing. The main customer, admin, ordering, inventory, notification, and responsive-design workflows were checked during development.

- Automated tests: 12
- Automated tests passed: 12
- Automated tests failed: 0
- Manual functional test cases: 36
- Manual test cases passed: 36
- Manual test cases failed: 0

## Automated Tests

The automated tests are available in the `DailyMart.Tests` project.

| No. | Test Case | Expected Result | Status |
|---:|---|---|---|
| 1 | Selling price uses discount price when a discount exists | Discount price is returned | Passed |
| 2 | Selling price uses regular price when no discount exists | Regular price is returned | Passed |
| 3 | Product is in stock when stock quantity is available | `IsInStock` returns true | Passed |
| 4 | Product is out of stock when stock quantity is zero | `IsInStock` returns false | Passed |
| 5 | Product is expired when expiry date has passed | `IsExpired` returns true | Passed |
| 6 | Product is near expiry when expiry is within three days | `IsNearExpiry` returns true | Passed |
| 7 | Cart subtotal adds all cart item totals | Correct subtotal is calculated | Passed |
| 8 | Cart total quantity adds all item quantities | Correct quantity is calculated | Passed |
| 9 | Cart item line total multiplies quantity and unit price | Correct line total is calculated | Passed |
| 10 | Order item line total multiplies quantity and unit price | Correct line total is calculated | Passed |
| 11 | Recipe bundle total adds ingredient totals | Correct bundle total is calculated | Passed |
| 12 | Empty cart has zero subtotal and quantity | Both values are zero | Passed |

### Automated Test Command

```powershell
dotnet test DailyMart.Tests/DailyMart.Tests.csproj