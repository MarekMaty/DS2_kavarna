namespace DS2_Kavarna.Models;

// Mapuje tabulku OBJEDNAVKY
public class Objednavka
{
    public int      ObjednavkaId    { get; set; }
    public int?     ZakaznikId      { get; set; }
    public int      SmenaId         { get; set; }
    public DateTime DatumObjednavky { get; set; }
    public decimal  CenaCelkem      { get; set; }
    public string   Stav            { get; set; } = "pending";
    public string?  Poznamka        { get; set; }
}
