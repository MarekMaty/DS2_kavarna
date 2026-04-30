using System.Data;
using DS2_Kavarna.Models;
using Oracle.ManagedDataAccess.Client;

namespace DS2_Kavarna.ORM;

public class SmenaRepository
{
    // ORM mapování: řádek DataReaderu → objekt Smena
    private static Smena Map(IDataReader r) => new()
    {
        SmenaId    = Convert.ToInt32(r["SMENA_ID"]),
        BaristaId  = Convert.ToInt32(r["BARISTA_ID"]),
        DatumSmeny = Convert.ToDateTime(r["DATUM_SMENY"]),
        Aktivni    = Convert.ToInt32(r["AKTIVNI"]) == 1
    };

    // Vrátí dnešní směnu podle ID, nebo null pokud neexistuje nebo není dnešní
    public Smena? GetTodayById(OracleConnection conn, OracleTransaction tx, int smenaId)
    {
        using var cmd = new OracleCommand(@"
            SELECT smena_id, barista_id, datum_smeny, aktivni
            FROM   SMENY
            WHERE  smena_id   = :id
              AND  datum_smeny = TRUNC(SYSDATE)",
            conn)
        { Transaction = tx };
        cmd.Parameters.Add("id", OracleDbType.Int32).Value = smenaId;
        using var r = cmd.ExecuteReader();
        return DbMapper.ReadOne(r, Map);
    }
}
