using System.Data.Common;

namespace Vivunity;

public static class Db
{
    public static async Task<int> ExecuteAsync(
        IAppBase app,
        string dbName,
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        await using var conn = AppDatabaseConnection.Create(app, dbName);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        BindParams(cmd, parameters);
        return await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<List<T>> QueryAsync<T>(
        IAppBase app,
        string dbName,
        string sql,
        (string Name, object? Value)[] parameters,
        Func<DbDataReader, T> map)
    {
        await using var conn = AppDatabaseConnection.Create(app, dbName);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        BindParams(cmd, parameters);

        var results = new List<T>();
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            results.Add(map(reader));
        }

        return results;
    }

    public static async Task<List<T>> QueryAsync<T>(
        IAppBase app,
        string dbName,
        string sql,
        Func<DbDataReader, T> map)
    {
        return await QueryAsync(app, dbName, sql, [], map);
    }

    public static async Task<T?> ScalarAsync<T>(
        IAppBase app,
        string dbName,
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        await using var conn = AppDatabaseConnection.Create(app, dbName);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        BindParams(cmd, parameters);

        var result = await cmd.ExecuteScalarAsync();

        if (result is null or DBNull)
        {
            return default;
        }

        return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }

    public static async Task ExecuteBatchAsync(
        IAppBase app,
        string dbName,
        string sql)
    {
        await using var conn = AppDatabaseConnection.Create(app, dbName);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static void BindParams(DbCommand cmd, (string Name, object? Value)[] parameters)
    {
        foreach (var (name, value) in parameters)
        {
            var param = cmd.CreateParameter();
            param.ParameterName = name;
            param.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(param);
        }
    }
}
