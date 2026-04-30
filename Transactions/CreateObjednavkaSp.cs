using System.Data;
using DS2_Kavarna.Models;
using DS2_Kavarna.ORM;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace DS2_Kavarna.Transactions;

/// <summary>
/// Volá uloženou proceduru kavarna_pkg.create_objednavka v Oracle databázi.
///
/// Položky objednávky jsou předávány jako PL/SQL asociativní pole (PLSQLAssociativeArray)
/// – tři paralelní pole: napoj_ids, mnozstvi, specialni_pozadavky.
/// Veškerá transakční logika (kontroly, INSERT, UPDATE, COMMIT/ROLLBACK) běží v PL/SQL.
/// Výsledek je předán zpět přes výstupní parametry o_objednavka_id, o_cena_celkem, o_chyba.
/// </summary>
public class CreateObjednavkaSp
{
    private readonly DbContext _db;

    public CreateObjednavkaSp(DbContext db)
    {
        _db = db;
    }

    public TransactionResult Execute(
        int?               zakaznikId,
        int                smenaId,
        List<PolozkaInput> polozky,
        string?            poznamka = null)
    {
        using var conn = _db.OpenConnection();
        using var cmd  = new OracleCommand("kavarna_pkg.create_objednavka", conn)
        {
            CommandType = CommandType.StoredProcedure
        };

        // Skalární vstupní parametry
        cmd.Parameters.Add(new OracleParameter("p_zakaznik_id", OracleDbType.Int32)
        {
            Direction = ParameterDirection.Input,
            Value     = zakaznikId.HasValue ? (object)zakaznikId.Value : DBNull.Value
        });
        cmd.Parameters.Add(new OracleParameter("p_smena_id", OracleDbType.Int32)
        {
            Direction = ParameterDirection.Input,
            Value     = smenaId
        });

        int count = polozky.Count;

        // Asociativní pole pro napoj_ids
        cmd.Parameters.Add(new OracleParameter("p_napoj_ids", OracleDbType.Int32)
        {
            Direction      = ParameterDirection.Input,
            CollectionType = OracleCollectionType.PLSQLAssociativeArray,
            Value          = polozky.Select(p => p.NapojId).ToArray(),
            Size           = count
        });

        // Asociativní pole pro mnozstvi
        cmd.Parameters.Add(new OracleParameter("p_mnozstvi", OracleDbType.Int32)
        {
            Direction      = ParameterDirection.Input,
            CollectionType = OracleCollectionType.PLSQLAssociativeArray,
            Value          = polozky.Select(p => p.Mnozstvi).ToArray(),
            Size           = count
        });

        // Asociativní pole pro specialni_pozadavky (prázdný řetězec → NULLIF v PL/SQL)
        cmd.Parameters.Add(new OracleParameter("p_spec_poz", OracleDbType.Varchar2)
        {
            Direction      = ParameterDirection.Input,
            CollectionType = OracleCollectionType.PLSQLAssociativeArray,
            Value          = polozky.Select(p => p.SpecialniPozadavky ?? "").ToArray(),
            Size           = count,
            ArrayBindSize  = Enumerable.Repeat(500, count).ToArray()
        });

        cmd.Parameters.Add(new OracleParameter("p_poznamka", OracleDbType.Varchar2)
        {
            Direction = ParameterDirection.Input,
            Value     = poznamka != null ? (object)poznamka : DBNull.Value
        });

        // Výstupní parametry
        var outId = new OracleParameter("o_objednavka_id", OracleDbType.Int32)
        {
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outId);

        var outCena = new OracleParameter("o_cena_celkem", OracleDbType.Decimal)
        {
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(outCena);

        var outChyba = new OracleParameter("o_chyba", OracleDbType.Varchar2)
        {
            Direction = ParameterDirection.Output,
            Size      = 500
        };
        cmd.Parameters.Add(outChyba);

        try
        {
            cmd.ExecuteNonQuery();

            string chyba = outChyba.Value?.ToString() ?? "";
            if (!string.IsNullOrEmpty(chyba))
                return TransactionResult.Fail(chyba);

            int     id   = ((OracleDecimal)outId.Value).ToInt32();
            decimal cena = ((OracleDecimal)outCena.Value).ToDecimal();
            return TransactionResult.Ok(id, cena);
        }
        catch (OracleException ex)
        {
            return TransactionResult.Fail($"Oracle chyba {ex.Number}: {ex.Message}");
        }
    }
}
