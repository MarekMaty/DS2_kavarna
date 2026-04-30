namespace DS2_Kavarna.Models;

// Mapuje tabulku NAPOJE
public class Napoj
{
    public int     NapojId    { get; set; }
    public string  Nazev      { get; set; } = string.Empty;
    public string? Popis      { get; set; }
    public decimal CenaFiksni { get; set; }
    public bool    Aktivni    { get; set; }
}
