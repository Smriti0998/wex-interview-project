# WEX Purchase Exchange

An application for storing USD purchase transactions and retrieving them converted to currencies supported by the U.S. Treasury Reporting Rates of Exchange API.

## Stack

- ASP.NET Core 10 Web API
- MySQL with MySqlConnector
- React 18 + Vite + TypeScript
- xUnit unit tests
- Docker Compose for local MySQL

## Requirements Covered

- Store a purchase with description, transaction date, and USD amount
- Validate description length, valid date, non-future transaction date, and positive amount
- Assign a unique identifier
- Search stored purchases by partial description and/or transaction date
- Update and delete stored purchases
- Retrieve one or more stored purchases converted to a target country currency
- Use the newest Treasury exchange rate less than or equal to the purchase date and no older than six months
- Return a clear error when no valid rate exists
- Round USD and converted amounts to two decimal places
- Provide a searchable Treasury country dropdown to avoid spelling errors

## Identifier Strategy

Purchases use a database-friendly internal primary key plus a public identifier:

- `internal_id`: `BIGINT AUTO_INCREMENT PRIMARY KEY`, used only by MySQL
- `public_id`: UUID v7 string, exposed through the API as `id`

This keeps clustered indexes efficient while avoiding predictable public identifiers.

## Quick Start

1. Start MySQL:

```powershell
docker compose up -d mysql
```

2. Start the API:

```powershell
dotnet run --project src/WexPurchaseExchange.Api
```

3. Start the React client:

```powershell
cd frontend
npm install
npm run dev
```

4. Open the client at `http://localhost:5173`.

The API runs at `http://localhost:5088` by default. Swagger is available at `http://localhost:5088/swagger`.

## Configuration

The API reads configuration from environment variables and `appsettings.json`.

| Setting | Default | Description |
| --- | --- | --- |
| `ConnectionStrings__Purchases` | local Docker MySQL | MySQL connection string |
| `TreasuryApi__BaseUrl` | `https://api.fiscaldata.treasury.gov/services/api/fiscal_service/` | Fiscal Data API base URL |
| `AllowedOrigins__0` | `http://localhost:5173` | CORS origin for the React dev server |

## User Attribution

Purchase creation stamps `created_by_user` from the current request, and purchase updates stamp `modified_by_user` and `modified_at_utc`. In production, this is intended to come from authenticated user claims. For local/demo use, send an `X-User-Id` header; if no user is available, the API falls back to `system`.

## Database Table

The `purchase_transactions` table stores:

- `internal_id`: database primary key
- `public_id`: public purchase identifier returned by the API
- `description`
- `transaction_date`
- `amount_usd`
- `created_at_utc`
- `created_by_user`
- `modified_at_utc`
- `modified_by_user`

## API Examples

Create a purchase:

```http
POST /api/purchases
Content-Type: application/json

{
  "description": "Fuel purchase",
  "transactionDate": "2024-03-15",
  "amount": 42.219
}
```

Retrieve a converted purchase:

```http
GET /api/purchases/{id}/conversion?country=Canada
```

Search purchases:

```http
GET /api/purchases/search?description=Fuel&transactionDate=2024-03-15
```

Update a purchase:

```http
PUT /api/purchases/{id}
Content-Type: application/json

{
  "description": "Hotel",
  "transactionDate": "2024-03-16",
  "amount": 100.235
}
```

Delete a purchase:

```http
DELETE /api/purchases/{id}
```

Response:

```json
{
  "id": "7c67d676-2777-4c76-92e7-25f8a621f8f2",
  "description": "Fuel purchase",
  "transactionDate": "2024-03-15",
  "usdAmount": 42.22,
  "country": "Canada",
  "currency": "Dollar",
  "exchangeRate": 1.347,
  "exchangeRateDate": "2023-12-31",
  "convertedAmount": 56.86
}
```

## Project Layout

```text
src/WexPurchaseExchange.Api      ASP.NET Core API
tests/WexPurchaseExchange.Tests  Unit tests
frontend                         React client
docker-compose.yml               Local MySQL
```

More details are in the API and frontend README files.
