using Oracle.ManagedDataAccess.Client;

namespace DS2_Kavarna.ORM;

// Centrální místo pro otevírání připojení k Oracle databázi
public class DbContext
{
    private readonly string _connectionString;

    public DbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    public OracleConnection OpenConnection()
    {
        var conn = new OracleConnection(_connectionString);
        conn.Open();
        return conn;
    }
}
