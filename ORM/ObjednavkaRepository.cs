using System.Data;
using DS2_Kavarna.Models;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace DS2_Kavarna.ORM;

public class ObjednavkaRepository
{
    // Vloží hlavičku objednávky a vrátí vygenerované objednavka_id (RETURNING INTO)
    public int Insert(OracleConnection conn, OracleTransaction tx, Objednavka o)
    {
        using var cmd = new OracleCommand(@"
            INSERT INTO OBJEDNAVKY(zakaznik_id, smena_id, datum_objednavky,
                                   cena_celkem, stav, poznamka)
            VALUES (:zakaznik_id, :smena_id, SYSTIMESTAMP,
                    :cena_celkem, :stav, :poznamka)
            RETURNING objednavka_id INTO :new_id",
            conn)
        { Transaction = tx };

        cmd.Parameters.Add("zakaznik_id", OracleDbType.Int32).Value =
            o.ZakaznikId.HasValue ? (object)o.ZakaznikId.Value : DBNull.Value;
        cmd.Parameters.Add("smena_id",    OracleDbType.Int32).Value    = o.SmenaId;
        cmd.Parameters.Add("cena_celkem", OracleDbType.Decimal).Value  = o.CenaCelkem;
        cmd.Parameters.Add("stav",        OracleDbType.Varchar2).Value = o.Stav;
        cmd.Parameters.Add("poznamka",    OracleDbType.Varchar2).Value =
            o.Poznamka != null ? (object)o.Poznamka : DBNull.Value;

        var newIdParam = new OracleParameter("new_id", OracleDbType.Int32)
        {
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(newIdParam);
        cmd.ExecuteNonQuery();

        return ((OracleDecimal)newIdParam.Value).ToInt32();
    }

    // Vloží jednu položku objednávky
    public void InsertPolozka(OracleConnection conn, OracleTransaction tx, PolozkaObjednavky p)
    {
        using var cmd = new OracleCommand(@"
            INSERT INTO POLOZKY_OBJEDNAVKY(objednavka_id, napoj_id, mnozstvi, specialni_pozadavky)
            VALUES (:objednavka_id, :napoj_id, :mnozstvi, :spec_poz)",
            conn)
        { Transaction = tx };
        cmd.Parameters.Add("objednavka_id", OracleDbType.Int32).Value    = p.ObjednavkaId;
        cmd.Parameters.Add("napoj_id",      OracleDbType.Int32).Value    = p.NapojId;
        cmd.Parameters.Add("mnozstvi",      OracleDbType.Int32).Value    = p.Mnozstvi;
        cmd.Parameters.Add("spec_poz",      OracleDbType.Varchar2).Value =
            p.SpecialniPozadavky != null ? (object)p.SpecialniPozadavky : DBNull.Value;
        cmd.ExecuteNonQuery();
    }
}
