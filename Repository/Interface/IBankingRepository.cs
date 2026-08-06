using SimpleBankingAPI_V2.Models;

namespace SimpleBankingAPI_V2.Repository.Interface;

public interface IBankingRepository
{
    Task<bool> EmailExistsAsync(string email);
    Task<Account?> GetAccountByNumberAsync(string accountNumber);
    Task<IEnumerable<Account>> GetActiveAccountsAsync();
    Task<Account> AddAccountAsync(Account account);
    Task UpdateAccountAsync(Account account);
    Task AddTransactionAsync(Transaction transaction);
    Task AddTransactionsAsync(params Transaction[] transactions);
    Task TransferAsync(Account senderAccount, Account receiverAccount, Transaction debitTransaction, Transaction creditTransaction);
    Task<IEnumerable<Transaction>> GetTransactionsByAccountAsync(string accountNumber);
}
