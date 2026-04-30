namespace DS2_Kavarna.Models;

// Mapuje tabulku SMENY
public class Smena
{
    public int      SmenaId    { get; set; }
    public int      BaristaId  { get; set; }
    public DateTime DatumSmeny { get; set; }
    public bool     Aktivni    { get; set; }
}
