namespace SimpleBankingAPI_V2.Data;

public static class DbQueries
{
    public const string EmailExists = """
                                      SELECT 
                                          COUNT(1) 
                                      FROM 
                                          Accounts 
                                      WHERE 
                                          LOWER(Email) = LOWER(@Email)
                                      """;

    public const string GetAccountByNumber = """
                                             SELECT
                                                 *
                                             FROM
                                                 Accounts
                                             WHERE
                                                 AccountNumber = @accountNumber;
                                             """;

    public const string GetActiveAccounts = """
                                            SELECT 
                                                *
                                            FROM 
                                                Accounts
                                            WHERE 
                                                IsDeleted = 0
                                            """;

    public const string AddAccount = """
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

    public const string UpdateAccount = """
                                        UPDATE Accounts
                                        SET FirstName = @FirstName,
                                            LastName = @LastName,
                                            PhoneNumber = @PhoneNumber,
                                            Balance = @Balance,
                                            IsDeleted = @IsDeleted
                                        WHERE AccountNumber = @AccountNumber
                                        """;

    public const string AddTransaction = """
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

    public const string GetTransactionsByAccount = """
                                                   SELECT 
                                                       *
                                                   FROM 
                                                       Transactions 
                                                   WHERE 
                                                       AccountNumber = @AccountNumber 
                                                   ORDER BY 
                                                       Date ASC;
                                                   """;
}