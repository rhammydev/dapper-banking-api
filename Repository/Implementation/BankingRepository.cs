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
        const string query = """
                             SELECT 
                                 COUNT(1) 
                             FROM 
                                 Accounts 
                             WHERE 
                                 LOWER(Email) = LOWER(@Email)
                             """;
        var count = await WithConnectionAsync(c => c
            .QuerySingleOrDefaultAsync<int>(query, new { Email = email }));
        return count > 0;
    }

    public async Task<Account?> GetAccountByNumberAsync(string accountNumber)
    {
        const string sql = """
                           SELECT
                               *
                           FROM
                               Accounts
                           WHERE
                               AccountNumber = @accountNumber;
                           """;
        return await WithConnectionAsync(c => c
            .QuerySingleOrDefaultAsync<Account>(sql, new { AccountNumber = accountNumber }));
    }

    public async Task<IEnumerable<Account>> GetActiveAccountsAsync()
    {
        const string sql = """
                           SELECT 
                               *
                           FROM 
                               Accounts
                           WHERE 
                               IsDeleted = 0
                           """;
        var result = await WithConnectionAsync(c => c.QueryAsync<Account>(sql));
        return result.ToList(); 
    }

    public async Task<Account> AddAccountAsync(Account account)
    {
        account.Id = Guid.NewGuid();
        account.IsDeleted = false;
        const string sql = """
                           INSERT INTO Accounts (
                            Id,
                            FirstName,
                            LastName,
                            AccountNumber,
                            PhoneNumber,
                            Email,
                            Balance, 
                            IsDeleted, 
                            CreatedAt
                            ) 
                           VALUES (
                            @Id,
                            @FirstName,
                            @LastName,
                            @AccountNumber,
                            @PhoneNumber,
                            @Email,
                            @Balance,
                            @IsDeleted,
                            @CreatedAt
                            );
                           """;

        await WithConnectionAsync(c => c.ExecuteAsync(sql, account));
        return account;
    }

    public async Task UpdateAccountAsync(Account account)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        const string sql = """
                           UPDATE Accounts
                           SET FirstName = @FirstName,
                               LastName = @LastName,
                               PhoneNumber = @PhoneNumber,
                               Balance = @Balance,
                               IsDeleted = @IsDeleted
                           WHERE AccountNumber = @AccountNumber
                           """;

        await connection.ExecuteAsync(sql, account);
    }

    public async Task AddTransactionAsync(Transaction transaction)
    {
       using var connection = await _connectionFactory.CreateConnectionAsync();
       transaction.Id = Guid.NewGuid();
       const string sql = """
                          INSERT INTO Transactions (
                            Id, 
                            AccountNumber, 
                            TransactionType, 
                            Description, 
                            Amount, 
                            Naration, 
                            Reference, 
                            SenderAccountNumber, 
                            SenderName, 
                            ReceiverAccountNumber, 
                            ReceiverName, 
                            Date)
                          VALUES (
                            @Id,
                            @AccountNumber,
                            @TransactionType,
                            @Description,
                            @Amount,
                            @Naration,
                            @Reference,
                            @SenderAccountNumber,
                            @SenderName,
                            @ReceiverAccountNumber,
                            @ReceiverName,
                            @Date
                            );
                          """;
       await connection.ExecuteAsync(sql, transaction);
    }

    public async Task AddTransactionsAsync(params Transaction[] transactions)
    {
       using var connection = await _connectionFactory.CreateConnectionAsync();
       foreach (var t in transactions) t.Id = Guid.NewGuid();
       const string sql = """
                          INSERT INTO Transactions (
                            Id, 
                            AccountNumber, 
                            TransactionType, 
                            Description, 
                            Amount, 
                            Naration, 
                            Reference, 
                            SenderAccountNumber, 
                            SenderName, 
                            ReceiverAccountNumber, 
                            ReceiverName, 
                            Date
                            )
                          VALUES (
                            @Id,
                            @AccountNumber,
                            @TransactionType,
                            @Description,
                            @Amount,
                            @Naration,
                            @Reference,
                            @SenderAccountNumber,
                            @SenderName,
                            @ReceiverAccountNumber,
                            @ReceiverName,
                            @Date
                            );
                          """;
       await connection.ExecuteAsync(sql, transactions);
    }

    public async Task<IEnumerable<Transaction>> GetTransactionsByAccountAsync(string accountNumber)
    {
        using var connection = await _connectionFactory.CreateConnectionAsync();
        const string sql = """
                            SELECT 
                                *
                            FROM 
                                Transactions 
                            WHERE 
                                AccountNumber = @AccountNumber 
                            ORDER BY 
                                Date ASC;
                            """;
        var result = await connection.QueryAsync<Transaction>(sql, new { AccountNumber = accountNumber });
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

            const string updateSql = """
                                     UPDATE Accounts
                                     SET FirstName = @FirstName,
                                         LastName = @LastName,
                                         PhoneNumber = @PhoneNumber,
                                         Balance = @Balance,
                                         IsDeleted = @IsDeleted
                                     WHERE AccountNumber = @AccountNumber
                                     """;

            const string insertSql = """
                                     INSERT INTO Transactions (
                                        Id, 
                                        AccountNumber, 
                                        TransactionType, 
                                        Description, 
                                        Amount, 
                                        Naration, 
                                        Reference, 
                                        SenderAccountNumber, 
                                        SenderName, 
                                        ReceiverAccountNumber, 
                                        ReceiverName, 
                                        Date
                                        )
                                     VALUES (
                                        @Id,
                                        @AccountNumber,
                                        @TransactionType,
                                        @Description,
                                        @Amount,
                                        @Naration,
                                        @Reference,
                                        @SenderAccountNumber,
                                        @SenderName,
                                        @ReceiverAccountNumber,
                                        @ReceiverName,
                                        @Date
                                        );
                                     """;

            await connection.ExecuteAsync(updateSql, senderAccount, transaction);
            await connection.ExecuteAsync(updateSql, receiverAccount, transaction);
            await connection.ExecuteAsync(insertSql, new[] { debitTransaction, creditTransaction }, transaction);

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
