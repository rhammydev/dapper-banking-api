using System.Data;
using Dapper;
using SimpleBankingAPI_V2.Data;
using SimpleBankingAPI_V2.Models;
using SimpleBankingAPI_V2.Repository.Interface;

namespace SimpleBankingAPI_V2.Repository.Implementation;

public class BankingRepository(IDbConnectionFactory connectionFactory) : IBankingRepository
{
    private readonly IDbConnectionFactory _connectionFactory = connectionFactory;

    public async Task<bool> EmailExistsAsync(string email)
    {
        var count = await WithConnectionAsync(c => c
            .QuerySingleOrDefaultAsync<int>(DbQueries.EmailExists, new { Email = email }));
        return count > 0;
    }

    public async Task<Account?> GetAccountByNumberAsync(string accountNumber)
    {
        return await WithConnectionAsync(c => c
            .QuerySingleOrDefaultAsync<Account>(DbQueries.GetAccountByNumber, new { AccountNumber = accountNumber }));
    }

    public async Task<IEnumerable<Account>> GetActiveAccountsAsync()
    {
        var result = await WithConnectionAsync(c => c.QueryAsync<Account>(DbQueries.GetActiveAccounts));
        return result.ToList(); 
    }

    public async Task<Account> AddAccountAsync(Account account)
    {
        account.Id = Guid.NewGuid();
        account.IsDeleted = false;
        await WithConnectionAsync(c => c.ExecuteAsync(DbQueries.AddAccount, account));
        return account;
    }

    public async Task UpdateAccountAsync(Account account)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        await connection.ExecuteAsync(DbQueries.UpdateAccount, account);
    }

    public async Task AddTransactionAsync(Transaction transaction)
    {
       using var connection = await _connectionFactory.CreateConnectionAsync();
       transaction.Id = Guid.NewGuid();
       await connection.ExecuteAsync(DbQueries.AddTransaction, transaction);
    }

    public async Task AddTransactionsAsync(params Transaction[] transactions)
    {
       using var connection = await _connectionFactory.CreateConnectionAsync();
       foreach (var t in transactions) t.Id = Guid.NewGuid();
       await connection.ExecuteAsync(DbQueries.AddTransaction, transactions);
    }

    public async Task<IEnumerable<Transaction>> GetTransactionsByAccountAsync(string accountNumber)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        var result = await connection.QueryAsync<Transaction>(DbQueries.GetTransactionsByAccount, new { AccountNumber = accountNumber });
        return result.ToList();
    }

    public async Task TransferAsync(
        Account senderAccount,
        Account receiverAccount,
        Transaction debitTransaction,
        Transaction creditTransaction)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        using var transaction = connection.BeginTransaction();
        try
        {
            debitTransaction.Id = Guid.NewGuid();
            creditTransaction.Id = Guid.NewGuid();

            await connection.ExecuteAsync(DbQueries.UpdateAccount, senderAccount, transaction);
            await connection.ExecuteAsync(DbQueries.UpdateAccount, receiverAccount, transaction);
            await connection.ExecuteAsync(DbQueries.AddTransaction, new[] { debitTransaction, creditTransaction }, transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
    
    private async Task<T> WithConnectionAsync<T>(Func<IDbConnection, Task<T>> action)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        return await action(connection);
    }
}
