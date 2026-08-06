namespace SimpleBankingAPI_V2.DTOs.Response;

public class TransactionResponse
{
    public string TransactionType { get; set; } 
    
    public string AccountNumber { get; set; }
    
    public decimal Amount { get; set; }
    
    public string Naration { get; set; }
    
    public string Reference { get; set; }
    
    public string senderName { get; set; }
    
    public string receiverName { get; set; }
    
    public string receiverAccountNumber { get; set; }
    
    public DateTime CreatedAt { get; set; }
}