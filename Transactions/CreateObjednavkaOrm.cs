using DS2_Kavarna.Models;
using DS2_Kavarna.ORM;

namespace DS2_Kavarna.Transactions;

/// <summary>
/// Transakce CreateObjednavka implementovaná na aplikační vrstvě s použitím ORM.
///
/// Aplikační vrstva pracuje výhradně s doménovými objekty (Napoj, Smena, …).
/// Veškerý SQL je zapouzdřen v repozitářích; mapování řádků ↔ objekty probíhá
/// v DbMapper. OracleTransaction zajišťuje atomicitu – při jakékoliv chybě
/// se volá Rollback a nevznikne nekonzistentní stav v databázi.
/// </summary>
public class CreateObjednavkaOrm
{
    private readonly DbContext             _db;
    private readonly SmenaRepository      _smenaRepo;
    private readonly NapojRepository      _napojRepo;
    private readonly ObjednavkaRepository _objednavkaRepo;
    private readonly IngredienceRepository _ingredienceRepo;

    public CreateObjednavkaOrm(DbContext db)
    {
        _db              = db;
        _smenaRepo       = new SmenaRepository();
        _napojRepo       = new NapojRepository();
        _objednavkaRepo  = new ObjednavkaRepository();
        _ingredienceRepo = new IngredienceRepository();
    }

    public TransactionResult Execute(
        int?               zakaznikId,
        int                smenaId,
        List<PolozkaInput> polozky,
        string?            poznamka = null)
    {
        using var conn = _db.OpenConnection();
        var tx = conn.BeginTransaction();
        try
        {
            // 1) Ověření směny – musí existovat dnešní záznam a být aktivní
            var smena = _smenaRepo.GetTodayById(conn, tx, smenaId)
                ?? throw new InvalidOperationException("NEAKTIVNI_SMENA: Směna pro dnešní den nenalezena.");
            if (!smena.Aktivni)
                throw new InvalidOperationException("NEAKTIVNI_SMENA: Směna není aktivní.");

            decimal cenaCelkem = 0m;

            // 2) Pro každou položku: ověření nápoje + dostupnost ingrediencí
            foreach (var polozka in polozky)
            {
                var napoj = _napojRepo.GetById(conn, tx, polozka.NapojId)
                    ?? throw new InvalidOperationException(
                        $"NO_DATA_FOUND: Nápoj ID={polozka.NapojId} nenalezen.");

                if (!napoj.Aktivni)
                    throw new InvalidOperationException(
                        $"NEAKTIVNI_NAPOJ: Nápoj '{napoj.Nazev}' není v aktuálním menu.");

                var dostupnost = _napojRepo.GetIngredientAvailability(
                    conn, tx, polozka.NapojId, polozka.Mnozstvi);

                if (dostupnost.Any(d => d.Potreba > d.Skladem))
                    throw new InvalidOperationException(
                        $"NEDOSTATEK_INGREDIENCI: Nedostatek ingrediencí pro nápoj '{napoj.Nazev}'.");

                cenaCelkem += napoj.CenaFiksni * polozka.Mnozstvi;
            }

            // 3) Vložení hlavičky objednávky do OBJEDNAVKY
            int newId = _objednavkaRepo.Insert(conn, tx, new Objednavka
            {
                ZakaznikId = zakaznikId,
                SmenaId    = smenaId,
                CenaCelkem = cenaCelkem,
                Stav       = "pending",
                Poznamka   = poznamka
            });

            // 4) Vložení položek do POLOZKY_OBJEDNAVKY + odepsání ingrediencí ze skladu
            foreach (var polozka in polozky)
            {
                _objednavkaRepo.InsertPolozka(conn, tx, new PolozkaObjednavky
                {
                    ObjednavkaId       = newId,
                    NapojId            = polozka.NapojId,
                    Mnozstvi           = polozka.Mnozstvi,
                    SpecialniPozadavky = polozka.SpecialniPozadavky
                });
                _ingredienceRepo.DeductForItem(conn, tx, polozka.NapojId, polozka.Mnozstvi);
            }

            tx.Commit();
            return TransactionResult.Ok(newId, cenaCelkem);
        }
        catch (Exception ex)
        {
            tx.Rollback();
            return TransactionResult.Fail(ex.Message);
        }
        finally
        {
            tx.Dispose();
        }
    }
}
