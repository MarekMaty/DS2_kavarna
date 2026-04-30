using DS2_Kavarna.Config;
using DS2_Kavarna.Models;
using DS2_Kavarna.ORM;
using DS2_Kavarna.Transactions;

// Připojení k databázi – upravte DbConfig.ConnectionString dle vašeho prostředí
var db = new DbContext(DbConfig.ConnectionString);

// Ukázková objednávka: zákazník 42, směna 7, dva nápoje
var polozky = new List<PolozkaInput>
{
    new() { NapojId = 1, Mnozstvi = 2, SpecialniPozadavky = "bez cukru" },
    new() { NapojId = 3, Mnozstvi = 1 }
};

// ─────────────────────────────────────────────────────────────────────────────
// Přístup 1 – transakce na aplikační vrstvě s ORM
// Kontroly, INSERT a UPDATE provádí C# kód; atomicita je zajištěna
// OracleTransaction (BeginTransaction / Commit / Rollback).
// ─────────────────────────────────────────────────────────────────────────────
Console.WriteLine("=== Přístup 1: ORM transakce (aplikační vrstva) ===");
var ormResult = new CreateObjednavkaOrm(db).Execute(
    zakaznikId: 42,
    smenaId:    7,
    polozky:    polozky,
    poznamka:   "Testovací objednávka");

PrintResult(ormResult);

// ─────────────────────────────────────────────────────────────────────────────
// Přístup 2 – transakce jako uložená procedura volaná z aplikační vrstvy
// Veškerá logika běží v PL/SQL (kavarna_pkg.create_objednavka).
// Položky jsou předány jako PL/SQL asociativní pole (PLSQLAssociativeArray).
// ─────────────────────────────────────────────────────────────────────────────
Console.WriteLine("\n=== Přístup 2: Uložená procedura (kavarna_pkg.create_objednavka) ===");
var spResult = new CreateObjednavkaSp(db).Execute(
    zakaznikId: 42,
    smenaId:    7,
    polozky:    polozky,
    poznamka:   "Testovací objednávka (SP)");

PrintResult(spResult);

static void PrintResult(TransactionResult r)
{
    if (r.Success)
        Console.WriteLine($"  OK  | objednavka_id = {r.ObjednavkaId}, cena = {r.CenaCelkem:F2} Kč");
    else
        Console.WriteLine($"  ERR | {r.ErrorMessage}");
}
