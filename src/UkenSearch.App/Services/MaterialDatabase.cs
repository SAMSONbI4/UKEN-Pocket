using SQLite;
using UkenSearch.App.Models;

namespace UkenSearch.App.Services;

public sealed class MaterialDatabase(string databasePath) : IAsyncDisposable
{
    private readonly SemaphoreSlim _initialization = new(1, 1);
    private SQLiteAsyncConnection? _database;

    private async Task<SQLiteAsyncConnection> InitializeAsync()
    {
        if (_database is not null) return _database;
        await _initialization.WaitAsync();
        try
        {
            if (_database is not null) return _database;
            var database = new SQLiteAsyncConnection(databasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
            try
            {
                await database.CreateTableAsync<Material>();
                await database.RunInTransactionAsync(connection =>
                {
                    // Seed once, not on every empty list: deleting all rows must survive a restart.
                    if (connection.ExecuteScalar<int>("PRAGMA user_version") == 0)
                    {
                        if (connection.Table<Material>().Count() == 0)
                            connection.InsertAll(MaterialCatalog.CreateLibrary());
                        connection.Execute("PRAGMA user_version = 1");
                    }
                });
                _database = database;
                return database;
            }
            catch { await database.CloseAsync(); throw; }
        }
        finally { _initialization.Release(); }
    }

    public async Task<List<Material>> GetAllAsync() =>
        await (await InitializeAsync()).Table<Material>().OrderBy(x => x.Number).ToListAsync();

    public async Task SaveAsync(Material material)
    {
        var database = await InitializeAsync();
        var changed = material.DatabaseId == 0
            ? await database.InsertAsync(material)
            : await database.UpdateAsync(material);
        if (changed != 1) throw new InvalidOperationException("Materiał nie istnieje w bazie.");
    }

    public async Task DeleteAsync(Material material)
    {
        if (material.DatabaseId <= 0) throw new ArgumentException("Materiał nie jest zapisany.");
        await (await InitializeAsync()).DeleteAsync(material);
    }

    public async Task<int> GetNextNumberAsync()
    {
        var database = await InitializeAsync();
        // AUTOINCREMENT remembers removed rows too, keeping example IDs unique after deletion.
        return await database.ExecuteScalarAsync<int>(
            "SELECT MAX(COALESCE((SELECT seq FROM sqlite_sequence WHERE name = 'Material'), 0), " +
            "COALESCE((SELECT MAX(Number) FROM Material), 0)) + 1");
    }

    public async ValueTask DisposeAsync()
    {
        if (_database is not null) await _database.CloseAsync();
        _initialization.Dispose();
    }
}
