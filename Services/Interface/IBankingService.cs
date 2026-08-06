using SimpleBankingAPI_V2.DTOs.Request;
using SimpleBankingAPI_V2.DTOs.Response;

namespace SimpleBankingAPI_V2.Services.Interface;

public interface IBankingService
{
    Task<ApiResponse<AccountResponse>> CreateAccountAsync(CreateAccountRequest createAccountRequest);
    Task<ApiResponse<AccountResponse>> GetAccountAsync(string accountNumber);
    Task<ApiResponse<AccountResponse>> UpdateAccountAsync(string accountNumber, UpdateAccountRequest updateAccountRequest);
    Task<ApiResponse<bool>> DeleteAccountAsync(string accountNumber);
    Task<ApiResponse<bool>> ReactivateAccountAsync(string accountNumber);
    Task<ApiResponse<IEnumerable<AccountResponse>>> GetAllAccountAsync();
    Task<ApiResponse<TransferSummary>> TransferFundAsync(TransferRequest request);
    Task<ApiResponse<decimal>> DepositFundAsync(DepositRequest request);
    Task<ApiResponse<decimal>> WithdrawFundAsync(WithdrawRequest request);
    Task<ApiResponse<BalanceResponse>> GetBalanceAsync(string accountNumber);
    Task<ApiResponse<StatementResponse>> GetTransactionsHistoryAsync(string accountNumber, DateTime? fromDate = null, DateTime? toDate = null);
    Task<ApiResponse<BankDetailsResponse>> GetBankNameAsync();
}
