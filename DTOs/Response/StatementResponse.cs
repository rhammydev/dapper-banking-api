namespace SimpleBankingAPI_V2.DTOs.Response;

public class StatementResponse
{
    public string AccountNumber { get; set; }
    
    public string CustomerName { get; set; }
    
    public DateTime? FromDate { get; set; }
    
    public DateTime? ToDate { get; set; }
    
    public decimal OpeningBalance { get; set; }
    
    public decimal ClosingBalance { get; set; }
    
    public decimal TotalCredits { get; set; }
    
    public decimal TotalDebits { get; set; }
    
    public int TransactionsCount { get; set; }
    
    public IEnumerable<TransactionResponse> Transactions { get; set; }
}