namespace DS2_Kavarna.Models;

// Mapuje tabulku POLOZKY_OBJEDNAVKY
public class PolozkaObjednavky
{
    public int     ObjednavkaId       { get; set; }
    public int     NapojId            { get; set; }
    public int     Mnozstvi           { get; set; }
    public string? SpecialniPozadavky { get; set; }
}
