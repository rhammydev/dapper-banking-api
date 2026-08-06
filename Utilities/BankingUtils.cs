namespace SimpleBankingAPI_V2.Utilities;

public class BankingUtils
{
    public static readonly HashSet<string> GetCreditTransactionTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Deposit", "Credit"
    };
}