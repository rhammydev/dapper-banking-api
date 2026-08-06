namespace SimpleBankingAPI_V2.DTOs.Response;

public class AccountResponse
{
    public string AccountNumber { get; set; }
    public string CustomerName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
}