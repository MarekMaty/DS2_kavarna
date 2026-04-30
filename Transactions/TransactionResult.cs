namespace DS2_Kavarna.Transactions;

public class TransactionResult
{
    public bool    Success        { get; init; }
    public int     ObjednavkaId   { get; init; }
    public decimal CenaCelkem     { get; init; }
    public string? ErrorMessage   { get; init; }

    public static TransactionResult Ok(int id, decimal cena) =>
        new() { Success = true, ObjednavkaId = id, CenaCelkem = cena };

    public static TransactionResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
