using System.Data;
using Microsoft.Data.SqlClient;
using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Data;

public class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Database connection string is missing.");
    }

    // Connected model: SqlConnection, SqlCommand and SqlDataReader.
    public async Task<Product?> GetProductByIdAsync(int id)
    {
        const string sql = "SELECT ProductId, Name, Price, Stock FROM Products WHERE ProductId = @ProductId;";
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new Product {
            ProductId = reader.GetInt32(0),
            Name = reader.GetString(1),
            Price = reader.GetDecimal(2),
            Stock = reader.GetInt32(3)
        };
    }

    // Disconnected model: SqlDataAdapter fills a DataSet.
    public async Task<List<Product>> GetAllProductsDisconnectedAsync()
    {
        const string sql = "SELECT ProductId, Name, Price, Stock FROM Products ORDER BY ProductId;";
        var dataSet = new DataSet();

        await using (var connection = new SqlConnection(_connectionString))
        using (var adapter = new SqlDataAdapter(sql, connection))
        {
            await connection.OpenAsync();
            adapter.Fill(dataSet, "Products");
        }

        var products = new List<Product>();
        if (dataSet.Tables["Products"] is not DataTable table) return products;

        foreach (DataRow row in table.Rows)
        {
            products.Add(new Product {
                ProductId = Convert.ToInt32(row["ProductId"]),
                Name = Convert.ToString(row["Name"]) ?? "",
                Price = Convert.ToDecimal(row["Price"]),
                Stock = Convert.ToInt32(row["Stock"])
            });
        }
        return products;
    }

    public async Task<int> AddProductAsync(Product product)
    {
        const string sql = @"INSERT INTO Products (Name, Price, Stock)
                             VALUES (@Name, @Price, @Stock);
                             SELECT CAST(SCOPE_IDENTITY() AS INT);";
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        await connection.OpenAsync();
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateProductAsync(int id, Product product)
    {
        const string sql = @"UPDATE Products SET Name=@Name, Price=@Price, Stock=@Stock
                             WHERE ProductId=@ProductId;";
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteProductAsync(int id)
    {
        const string sql = "DELETE FROM Products WHERE ProductId=@ProductId;";
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    // Both order tables are modified in one transaction: all succeed or all roll back.
    public async Task<int> CreateOrderAsync(CreateOrderRequest request)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            const string orderSql = @"INSERT INTO Orders (CustomerName, OrderDate)
                                      VALUES (@CustomerName, GETDATE());
                                      SELECT CAST(SCOPE_IDENTITY() AS INT);";
            int orderId;
            await using (var cmd = new SqlCommand(orderSql, connection, transaction))
            {
                cmd.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 100).Value = request.CustomerName;
                orderId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            foreach (var item in request.Items)
            {
                // Lock/check stock and decrement it atomically before inserting the order item.
                const string stockSql = @"UPDATE Products
                    SET Stock = Stock - @Quantity
                    WHERE ProductId = @ProductId AND Stock >= @Quantity;";
                await using (var stockCommand = new SqlCommand(stockSql, connection, transaction))
                {
                    stockCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                    stockCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                    if (await stockCommand.ExecuteNonQueryAsync() == 0)
                        throw new InvalidOperationException("Product does not exist or stock is insufficient.");
                }

                const string itemSql = @"INSERT INTO OrderItems (OrderId, ProductId, Quantity)
                                         VALUES (@OrderId, @ProductId, @Quantity);";
                await using var itemCommand = new SqlCommand(itemSql, connection, transaction);
                itemCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                itemCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                itemCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                await itemCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return orderId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
        var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = product.Price;
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = product.Stock;
    }
}
