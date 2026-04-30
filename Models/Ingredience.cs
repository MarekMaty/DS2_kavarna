namespace DS2_Kavarna.Models;

// Mapuje tabulku INGREDIENCE
public class Ingredience
{
    public int     IngredienceId { get; set; }
    public string  Nazev         { get; set; } = string.Empty;
    public decimal Skladem       { get; set; }
}
