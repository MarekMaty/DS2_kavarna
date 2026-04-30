using System.Data;
using DS2_Kavarna.Models;
using Oracle.ManagedDataAccess.Client;

namespace DS2_Kavarna.ORM;

public class NapojRepository
{
    // ORM mapování: řádek DataReaderu → objekt Napoj
    private static Napoj Map(IDataReader r) => new()
    {
        NapojId    = Convert.ToInt32(r["NAPOJ_ID"]),
        Nazev      = r["NAZEV"]?.ToString() ?? string.Empty,
        CenaFiksni = Convert.ToDecimal(r["CENA_FIKSNI"]),
        Aktivni    = Convert.ToInt32(r["AKTIVNI"]) == 1
    };

    public Napoj? GetById(OracleConnection conn, OracleTransaction tx, int napojId)
    {
        using var cmd = new OracleCommand(
            "SELECT napoj_id, nazev, cena_fiksni, aktivni FROM NAPOJE WHERE napoj_id = :id",
            conn)
        { Transaction = tx };
        cmd.Parameters.Add("id", OracleDbType.Int32).Value = napojId;
        using var r = cmd.ExecuteReader();
        return DbMapper.ReadOne(r, Map);
    }

    // Vrátí dostupnost ingrediencí pro daný nápoj a požadované množství
    public List<(int IngredienceId, decimal Potreba, decimal Skladem)> GetIngredientAvailability(
        OracleConnection conn, OracleTransaction tx, int napojId, int mnozstvi)
    {
        using var cmd = new OracleCommand(@"
            SELECT ri.ingredience_id,
                   ri.mnozstvi * :mnozstvi AS potreba,
                   i.skladem
            FROM   RECEPTY_INGREDIENCE ri
            JOIN   INGREDIENCE i ON i.ingredience_id = ri.ingredience_id
            WHERE  ri.napoj_id = :napoj_id",
            conn)
        { Transaction = tx };
        cmd.Parameters.Add("mnozstvi",  OracleDbType.Int32).Value = mnozstvi;
        cmd.Parameters.Add("napoj_id",  OracleDbType.Int32).Value = napojId;
        using var r = cmd.ExecuteReader();
        return DbMapper.ReadAll(r, row => (
            Convert.ToInt32(row["INGREDIENCE_ID"]),
            Convert.ToDecimal(row["POTREBA"]),
            Convert.ToDecimal(row["SKLADEM"])
        ));
    }
}
