namespace DS2_Kavarna.Models;

// DTO – vstupní data jedné položky objednávky předávané do transakce
public class PolozkaInput
{
    public int     NapojId            { get; set; }
    public int     Mnozstvi           { get; set; }
    public string? SpecialniPozadavky { get; set; }
}
