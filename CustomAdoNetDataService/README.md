# Custom ADO.NET Data Service with Caching and Web API Endpoints

## Technologies
ASP.NET Core Web API (.NET 8), ADO.NET, Microsoft.Data.SqlClient, SQL Server and IMemoryCache.

## Requirements covered
- Connected model: SqlConnection, SqlCommand and SqlDataReader.
- Disconnected model: SqlDataAdapter fills a DataSet for the product-list endpoint.
- CRUD: Create, Read, Update and Delete product operations.
- Transaction: order and order-item inserts plus stock updates are committed together or rolled back together.
- REST API: JSON endpoints for products and orders.
- Caching: IMemoryCache stores the product list for a configurable number of minutes. Product changes invalidate the cached list.
- Security: all user-supplied SQL values use parameters.

## Setup
1. Install .NET 8 SDK and SQL Server / SQL Server Express.
2. Run `Database/Database.sql` in SQL Server Management Studio.
3. Change `ConnectionStrings:DefaultConnection` in `appsettings.json` to your SQL Server instance. Example for SQL Express: `Server=.\SQLEXPRESS;Database=AdoNetAssignmentDB;Trusted_Connection=True;TrustServerCertificate=True;`.
4. Open a terminal in the project folder and run:
   `dotnet restore`
   `dotnet run`
5. Use the local URL shown in the terminal with Postman.

## API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/products` | List products using DataSet and memory cache |
| GET | `/api/products/1` | Get a product by ID |
| POST | `/api/products` | Add a product |
| PUT | `/api/products/1` | Update a product |
| DELETE | `/api/products/1` | Delete a product |
| POST | `/api/orders` | Create an order using a transaction |

### Sample POST /api/products body
```json
{
  "name": "Headphones",
  "price": 1299.00,
  "stock": 15
}
```

### Sample POST /api/orders body
```json
{
  "customerName": "Amit",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 1 }
  ]
}
```

## Cache configuration
Set `CacheSettings:ExpirationMinutes` in `appsettings.json`. The default is 5 minutes. When a product is created, updated or deleted, the cached product list is removed so the next GET request reads fresh data.

## Conclusion
The application demonstrates connected and disconnected ADO.NET access, parameterized CRUD operations, transaction handling, RESTful JSON endpoints and configurable in-memory caching in a reusable repository-based design.
