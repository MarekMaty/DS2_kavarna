using Oracle.ManagedDataAccess.Client;

namespace DS2_Kavarna.ORM;

public class IngredienceRepository
{
    // Odepíše ingredience ze skladu pro daný nápoj a množství (jedna položka objednávky)
    public void DeductForItem(OracleConnection conn, OracleTransaction tx, int napojId, int mnozstvi)
    {
        using var cmd = new OracleCommand(@"
            UPDATE INGREDIENCE i
            SET    skladem = skladem - (
                       SELECT ri.mnozstvi * :mnozstvi
                       FROM   RECEPTY_INGREDIENCE ri
                       WHERE  ri.napoj_id       = :napoj_id
                         AND  ri.ingredience_id  = i.ingredience_id)
            WHERE  i.ingredience_id IN (
                       SELECT ingredience_id
                       FROM   RECEPTY_INGREDIENCE
                       WHERE  napoj_id = :napoj_id)",
            conn)
        { Transaction = tx, BindByName = true };
        cmd.Parameters.Add("mnozstvi", OracleDbType.Int32).Value = mnozstvi;
        cmd.Parameters.Add("napoj_id", OracleDbType.Int32).Value = napojId;
        cmd.ExecuteNonQuery();
    }
}
