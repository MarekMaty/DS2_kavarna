namespace DS2_Kavarna.Config;

public static class DbConfig
{
    // Upravte dle vašeho Oracle připojení (host, service name, přihlašovací údaje)
    public const string ConnectionString =
        "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=localhost)(PORT=1521))" +
        "(CONNECT_DATA=(SERVICE_NAME=XEPDB1)));User Id=kavarna;Password=kavarna123;";
}
