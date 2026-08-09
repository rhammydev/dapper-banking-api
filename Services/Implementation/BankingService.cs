using SimpleBankingAPI_V2.DTOs.Request;
using SimpleBankingAPI_V2.DTOs.Response;
using SimpleBankingAPI_V2.Models;
using SimpleBankingAPI_V2.Repository.Interface;
using SimpleBankingAPI_V2.Services.Interface;
using SimpleBankingAPI_V2.Utilities;
using static SimpleBankingAPI_V2.Utilities.BankingUtils;

namespace SimpleBankingAPI_V2.Services.Implementation;

public class BankingService(
    IBankingRepository repository,
    ILogger<BankingService> logger,
    IEmailService emailService,
    ISmsService smsService) : IBankingService
{
    private readonly IBankingRepository _repository = repository;
    private readonly ILogger<BankingService> _logger = logger;
    private readonly IEmailService _emailService = emailService;
    private readonly ISmsService _smsService = smsService;

    public async Task<ApiResponse<AccountResponse>> CreateAccountAsync(CreateAccountRequest createAccountRequest)
    {
        try
        {
            if (await _repository.EmailExistsAsync(createAccountRequest.Email))
            {
                _logger.LogError("Email already exists for {Email}", createAccountRequest.Email);
                return ApiResponse<AccountResponse>.FailureResponse("Email already exists");
            }

            var account = new Account()
            {
                FirstName = createAccountRequest.FirstName,
                LastName = createAccountRequest.LastName,
                AccountNumber = AccountNumberGenerator.GenerateAcct(),
                Email = createAccountRequest.Email,
                PhoneNumber = createAccountRequest.PhoneNumber,
                Balance = 0.00m,
                CreatedAt = DateTime.UtcNow
            };

            await _repository.AddAccountAsync(account);

            var customerName = $"{account.FirstName} {account.LastName}";
            await _emailService.SendWelcomeEmailAsync(account.Email, customerName, account.AccountNumber, account.Balance);
            await _smsService.SendSmsAsync(
                account.PhoneNumber,
                SmsUtils.GetWelcomeSms(customerName, account.AccountNumber, account.Balance));

            _logger.LogInformation("Successfully created account {AccountNumber}", account.AccountNumber);
            return ApiResponse<AccountResponse>.SuccessResponse(MapAccountToResponse(account));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "An error occurred during account creation");
            return ApiResponse<AccountResponse>.FailureResponse("An error occured during account creation");
        }
    }

    public async Task<ApiResponse<AccountResponse>> GetAccountAsync(string accountNumber)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            var inactiveResponse = ValidateActiveAccount<AccountResponse>(account, accountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            return ApiResponse<AccountResponse>.SuccessResponse(MapAccountToResponse(account!));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to retrieve account details");
            return ApiResponse<AccountResponse>.FailureResponse("Failed to retrieve account details");
        }
    }

    public async Task<ApiResponse<AccountResponse>> UpdateAccountAsync(string accountNumber, UpdateAccountRequest updateAccountRequest)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            var inactiveResponse = ValidateActiveAccount<AccountResponse>(account, accountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            account!.FirstName = updateAccountRequest.FirstName;
            account.LastName = updateAccountRequest.LastName;
            account.PhoneNumber = updateAccountRequest.PhoneNumber;

            await _repository.UpdateAccountAsync(account);

            var updatedFields = new Dictionary<string, string>
            {
                { "First Name", updateAccountRequest.FirstName },
                { "Last Name", updateAccountRequest.LastName },
                { "Phone Number", updateAccountRequest.PhoneNumber },
            };

            await _emailService.SendAccountUpdateEmailAsync(
                account.Email,
                $"{account.FirstName} {account.LastName}",
                account.AccountNumber,
                updatedFields);

            return ApiResponse<AccountResponse>.SuccessResponse(MapAccountToResponse(account));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to update account details");
            return ApiResponse<AccountResponse>.FailureResponse("Failed to update account details");
        }
    }

    public async Task<ApiResponse<bool>> DeleteAccountAsync(string accountNumber)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            if (account == null) return ApiResponse<bool>.FailureResponse("Account number not found");
            if (account.IsDeleted) return ApiResponse<bool>.FailureResponse("This account has already been deleted.");

            account.IsDeleted = true;
            await _repository.UpdateAccountAsync(account);

            await _emailService.SendAccountDeletionEmailAsync(
                account.Email,
                $"{account.FirstName} {account.LastName}",
                account.AccountNumber);

            return ApiResponse<bool>.SuccessResponse(true);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to delete account");
            return ApiResponse<bool>.FailureResponse("Failed to delete account");
        }
    }

    public async Task<ApiResponse<bool>> ReactivateAccountAsync(string accountNumber)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            if (account == null) return ApiResponse<bool>.FailureResponse("Account number not found");
            if (!account.IsDeleted) return ApiResponse<bool>.FailureResponse("This account has already been activated.");

            account.IsDeleted = false;
            await _repository.UpdateAccountAsync(account);

            await _emailService.SendAccountReactivationEmailAsync(
                account.Email,
                $"{account.FirstName} {account.LastName}",
                account.AccountNumber);

            return ApiResponse<bool>.SuccessResponse(true);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to reactivate account");
            return ApiResponse<bool>.FailureResponse("Failed to reactivate account");
        }
    }

    public async Task<ApiResponse<IEnumerable<AccountResponse>>> GetAllAccountAsync()
    {
        try
        {
            var accounts = await _repository.GetActiveAccountsAsync();
            return ApiResponse<IEnumerable<AccountResponse>>.SuccessResponse(accounts.Select(MapAccountToResponse));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to retrieve accounts");
            return ApiResponse<IEnumerable<AccountResponse>>.FailureResponse("Failed to retrieve accounts");
        }
    }

    public async Task<ApiResponse<TransferSummary>> TransferFundAsync(TransferRequest request)
    {
        try
        {
            if (request.SenderAccountNumber == request.ReceiverAccountNumber)
            {
                return ApiResponse<TransferSummary>.FailureResponse("Sender account number can not be the same as receiver account number");
            }

            var senderAccount = await _repository.GetAccountByNumberAsync(request.SenderAccountNumber);
            var receiverAccount = await _repository.GetAccountByNumberAsync(request.ReceiverAccountNumber);
            if (senderAccount == null || receiverAccount == null)
            {
                return ApiResponse<TransferSummary>.FailureResponse("Sender account number or receiver account not found");
            }

            if (senderAccount.IsDeleted)
            {
                return ApiResponse<TransferSummary>.FailureResponse($"This account {senderAccount.AccountNumber} has been deactivated. Please contact our support team for assistance.");
            }

            if (receiverAccount.IsDeleted)
            {
                return ApiResponse<TransferSummary>.FailureResponse($"This account {receiverAccount.AccountNumber} has been deactivated. Please contact our support team for assistance.");
            }

            if (senderAccount.Balance < request.Amount)
            {
                return ApiResponse<TransferSummary>.FailureResponse("Insufficient funds");
            }

            senderAccount.Balance -= request.Amount;
            receiverAccount.Balance += request.Amount;

            var reference = TransactionRefGenerator.GenerateRef("TRF");
            var senderName = $"{senderAccount.FirstName} {senderAccount.LastName}";
            var receiverName = $"{receiverAccount.FirstName} {receiverAccount.LastName}";

            var debitTransaction = new Transaction()
            {
                AccountNumber = senderAccount.AccountNumber,
                Amount = request.Amount,
                Reference = $"D-{reference}",
                Description = $"Debit of {request.Amount} from {senderAccount.AccountNumber}",
                TransactionType = "Debit",
                SenderName = senderName,
                SenderAccountNumber = senderAccount.AccountNumber,
                ReceiverAccountNumber = receiverAccount.AccountNumber,
                ReceiverName = receiverName,
                Naration = request.Naration,
                Date = DateTime.Now
            };

            var creditTransaction = new Transaction()
            {
                AccountNumber = receiverAccount.AccountNumber,
                Amount = request.Amount,
                Reference = $"C-{reference}",
                Description = $"Credit of {request.Amount} to {receiverAccount.AccountNumber}",
                TransactionType = "Credit",
                SenderName = senderName,
                SenderAccountNumber = senderAccount.AccountNumber,
                ReceiverAccountNumber = receiverAccount.AccountNumber,
                ReceiverName = receiverName,
                Naration = request.Naration,
                Date = DateTime.Now
            };

            await _repository.TransferAsync(senderAccount, receiverAccount, debitTransaction, creditTransaction);

            await SendTransferNotificationsAsync(senderAccount, receiverAccount, request.Amount, debitTransaction.Reference, creditTransaction.Reference);

            var response = new TransferSummary()
            {
                TransactionReference = debitTransaction.Reference,
                SenderAccountNumber = senderAccount.AccountNumber,
                ReceiverAccountNumber = receiverAccount.AccountNumber,
                Amount = request.Amount,
                SenderNewBalance = senderAccount.Balance,
                CreatedAt = DateTime.Now
            };

            return ApiResponse<TransferSummary>.SuccessResponse(response, "Fund transfer processed successfully");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to transfer funds");
            return ApiResponse<TransferSummary>.FailureResponse("Failed to transfer funds");
        }
    }

    public async Task<ApiResponse<decimal>> DepositFundAsync(DepositRequest request)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(request.AccountNumber);
            var inactiveResponse = ValidateActiveAccount<decimal>(account, request.AccountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            account!.Balance += request.Amount;
            var reference = TransactionRefGenerator.GenerateRef("DEP");
            var transaction = new Transaction()
            {
                AccountNumber = account.AccountNumber,
                Reference = reference,
                Amount = request.Amount,
                TransactionType = "Deposit",
                Naration = request.Naration,
                Date = DateTime.Now,
                Description = $"Deposit of  {request.Amount} to account {account.AccountNumber}",
                ReceiverAccountNumber = account.AccountNumber,
                ReceiverName = $"{account.FirstName} {account.LastName}",
            };

            await _repository.UpdateAccountAsync(account);
            await _repository.AddTransactionAsync(transaction);

            await _emailService.SendAccountDepositEmailAsync(
                account.Email,
                $"{account.FirstName} {account.LastName}",
                account.AccountNumber,
                request.Amount,
                account.Balance);
            await _smsService.SendSmsAsync(
                account.PhoneNumber,
                SmsUtils.GetDepositSms(account.AccountNumber, request.Amount, account.Balance, reference));

            return ApiResponse<decimal>.SuccessResponse(request.Amount);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to deposit account");
            return ApiResponse<decimal>.FailureResponse("Failed to deposit account");
        }
    }

    public async Task<ApiResponse<decimal>> WithdrawFundAsync(WithdrawRequest request)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(request.AccountNumber);
            var inactiveResponse = ValidateActiveAccount<decimal>(account, request.AccountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            if (account!.Balance < request.Amount)
            {
                return ApiResponse<decimal>.FailureResponse($"Insufficient balance for account {request.AccountNumber}");
            }

            account.Balance -= request.Amount;
            var reference = TransactionRefGenerator.GenerateRef("WDR");
            var transaction = new Transaction()
            {
                AccountNumber = account.AccountNumber,
                Reference = reference,
                Amount = request.Amount,
                TransactionType = "Withdrawal",
                Description = $"Withdrawal of {request.Amount} to account {account.AccountNumber}",
                Naration = "",
                SenderAccountNumber = account.AccountNumber,
                SenderName = $"{account.FirstName} {account.LastName}",
                Date = DateTime.Now,
            };

            await _repository.UpdateAccountAsync(account);
            await _repository.AddTransactionAsync(transaction);

            await _emailService.SendWithdrawalEmailAsync(
                account.Email,
                $"{account.FirstName} {account.LastName}",
                account.AccountNumber,
                transaction.Amount,
                account.Balance);
            await _smsService.SendSmsAsync(
                account.PhoneNumber,
                SmsUtils.GetWithdrawalSms(account.AccountNumber, request.Amount, account.Balance, reference));

            return ApiResponse<decimal>.SuccessResponse(request.Amount);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to withdraw account");
            return ApiResponse<decimal>.FailureResponse($"Failed to withdraw {request.Amount} from account {request.AccountNumber}");
        }
    }

    public async Task<ApiResponse<BalanceResponse>> GetBalanceAsync(string accountNumber)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            var inactiveResponse = ValidateActiveAccount<BalanceResponse>(account, accountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            await _smsService.SendSmsAsync(
                account!.PhoneNumber,
                SmsUtils.GetBalanceEnquirySms(account.AccountNumber, account.Balance));

            var response = new BalanceResponse()
            {
                AccountNumber = account.AccountNumber,
                CustomerName = $"{account.FirstName} {account.LastName}",
                Balance = account.Balance,
            };

            return ApiResponse<BalanceResponse>.SuccessResponse(response);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to retrieve balance");
            return ApiResponse<BalanceResponse>.FailureResponse("Failed to retrieve balance");
        }
    }

    public async Task<ApiResponse<StatementResponse>> GetTransactionsHistoryAsync(string accountNumber, DateTime? fromDate, DateTime? toDate)
    {
        try
        {
            var account = await _repository.GetAccountByNumberAsync(accountNumber);
            var inactiveResponse = ValidateActiveAccount<StatementResponse>(account, accountNumber);
            if (inactiveResponse != null) return inactiveResponse;

            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                return ApiResponse<StatementResponse>.FailureResponse("FromDate cannot be later than ToDate");
            }

            var startDate = fromDate?.Date;
            var endDate = toDate?.Date;
            var allTransactions = (await _repository.GetTransactionsByAccountAsync(account!.AccountNumber)).ToList();

            decimal TransactionAmount(Transaction transaction)
            {
                return GetCreditTransactionTypes.Contains(transaction.TransactionType)
                    ? transaction.Amount
                    : -transaction.Amount;
            }

            var openingBalance = startDate.HasValue
                ? allTransactions.Where(x => x.Date < startDate.Value).Sum(TransactionAmount)
                : 0;
            var transactionsInRange = allTransactions
                .Where(t => (!startDate.HasValue || t.Date >= startDate.Value) &&
                            (!endDate.HasValue || t.Date <= endDate.Value))
                .ToList();
            var totalCredits = transactionsInRange.Where(t => GetCreditTransactionTypes.Contains(t.TransactionType)).Sum(t => t.Amount);
            var totalDebits = transactionsInRange.Where(t => !GetCreditTransactionTypes.Contains(t.TransactionType)).Sum(t => t.Amount);

            var response = new StatementResponse()
            {
                AccountNumber = account.AccountNumber,
                CustomerName = $"{account.FirstName} {account.LastName}",
                FromDate = fromDate,
                ToDate = toDate,
                OpeningBalance = openingBalance,
                ClosingBalance = openingBalance + totalCredits - totalDebits,
                TotalCredits = totalCredits,
                TotalDebits = totalDebits,
                TransactionsCount = transactionsInRange.Count,
                Transactions = transactionsInRange.OrderByDescending(t => t.Date).Select(MapTransactionToResponse)
            };

            return ApiResponse<StatementResponse>.SuccessResponse(response);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to get transactions history");
            return ApiResponse<StatementResponse>.FailureResponse("Failed to get transactions history");
        }
    }

    public Task<ApiResponse<BankDetailsResponse>> GetBankNameAsync()
    {
        var response = new BankDetailsResponse()
        {
            BankName = "prestige",
            Description = "BANKING SUITE - NIGERIA"
        };

        return Task.FromResult(ApiResponse<BankDetailsResponse>.SuccessResponse(response));
    }

    private async Task SendTransferNotificationsAsync(
        Account senderAccount,
        Account receiverAccount,
        decimal amount,
        string debitReference,
        string creditReference)
    {
        await _emailService.SendTransferCreditEmailAsync(
            receiverAccount.Email,
            $"{receiverAccount.FirstName} {receiverAccount.LastName}",
            senderAccount.AccountNumber,
            receiverAccount.AccountNumber,
            amount,
            receiverAccount.Balance);

        await _emailService.SendTransferDebitEmailAsync(
            senderAccount.Email,
            $"{senderAccount.FirstName} {senderAccount.LastName}",
            senderAccount.AccountNumber,
            receiverAccount.AccountNumber,
            amount,
            senderAccount.Balance);

        await _smsService.SendSmsAsync(
            receiverAccount.PhoneNumber,
            SmsUtils.GetTransferCreditSms(receiverAccount.AccountNumber, amount, receiverAccount.Balance, creditReference));
        await _smsService.SendSmsAsync(
            senderAccount.PhoneNumber,
            SmsUtils.GetTransferDebitSms(senderAccount.AccountNumber, amount, senderAccount.Balance, debitReference));
    }

    private static ApiResponse<T>? ValidateActiveAccount<T>(Account? account, string accountNumber)
    {
        if (account == null)
        {
            return ApiResponse<T>.FailureResponse($"Account number {accountNumber} not found");
        }

        if (account.IsDeleted)
        {
            return ApiResponse<T>.FailureResponse("This account has been deactivated. Please contact our support team for assistance.");
        }

        return null;
    }

    private static AccountResponse MapAccountToResponse(Account account)
    {
        return new AccountResponse()
        {
            CustomerName = $"{account.FirstName} {account.LastName}",
            AccountNumber = account.AccountNumber,
            Email = account.Email,
            PhoneNumber = account.PhoneNumber,
            Balance = account.Balance,
            CreatedAt = account.CreatedAt
        };
    }

    private static TransactionResponse MapTransactionToResponse(Transaction transaction)
    {
        return new TransactionResponse()
        {
            TransactionType = transaction.TransactionType,
            AccountNumber = transaction.AccountNumber,
            Amount = transaction.Amount,
            Naration = transaction.Naration,
            Reference = transaction.Reference,
            CreatedAt = transaction.Date,
            senderName = transaction.SenderName ?? "",
            receiverName = transaction.ReceiverName ?? "",
            receiverAccountNumber = transaction.ReceiverAccountNumber ?? "",
        };
    }
}
