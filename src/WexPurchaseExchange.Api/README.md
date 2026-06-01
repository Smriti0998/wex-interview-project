# WEX Purchase Exchange API

ASP.NET Core API for storing purchases and converting them using the U.S. Treasury Reporting Rates of Exchange API.

The API uses MVC controllers derived from `ControllerBase` and is registered with `app.MapControllers()`.

## Run Locally

```powershell
docker compose up -d mysql
dotnet run --project src/WexPurchaseExchange.Api
```

The app creates its required table at startup for local developer convenience. For production, run the SQL in `Data/MySqlDatabaseInitializer.cs` through your normal migration/deployment process.

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `POST` | `/api/purchases` | Stores a USD purchase transaction |
| `GET` | `/api/purchases/search?description=Fuel&transactionDate=2024-03-15` | Searches purchases by partial description and/or exact transaction date |
| `GET` | `/api/purchases/{id}` | Retrieves the stored USD purchase |
| `PUT` | `/api/purchases/{id}` | Updates description, transaction date, and USD amount |
| `DELETE` | `/api/purchases/{id}` | Deletes a purchase |
| `GET` | `/api/purchases/{id}/conversion?country=Canada` | Converts the purchase to the target country's currency |
| `GET` | `/api/treasury/countries` | Lists Treasury-supported countries for the client dropdown |

## Validation and Rounding

- Descriptions are required and must not exceed 50 characters.
- Transaction dates must be valid and cannot be in the future.
- Amounts must be positive. The API rounds submitted USD amounts to two decimal places before storing.
- Converted amounts are rounded to two decimal places.

## Persistence

The MySQL table is `purchase_transactions`. It includes `amount_usd`, `created_at_utc`, `created_by_user`, `modified_at_utc`, and `modified_by_user` columns. Local startup creates or updates the table for developer convenience.

## Treasury API Behavior

The conversion service requests the latest rate for the target country where:

- `record_date <= transactionDate`
- `record_date >= transactionDate - 6 months`

If no matching rate is returned, the API responds with `422 Unprocessable Entity`.
