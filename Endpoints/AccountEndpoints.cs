using FluentValidation;
using SimpleBankingAPI_V2.DTOs.Request;
using SimpleBankingAPI_V2.DTOs.Response;
using SimpleBankingAPI_V2.Services.Interface;

namespace SimpleBankingAPI_V2.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/account")
            .WithTags("account");

        group.MapPost("/open-account", async (
            CreateAccountRequest request,
            IValidator<CreateAccountRequest> validator,
            IBankingService bankingService) =>
        {
            var validateResult = await validator.ValidateAsync(request);
            if (!validateResult.IsValid)
            {
                var errors = string.Join(" ", validateResult.Errors.Select(e => e.ErrorMessage));
                return Results.BadRequest(ApiResponse<AccountResponse>.FailureResponse(errors));
            }

            var response = await bankingService.CreateAccountAsync(request);
            return Results.Ok(response);
        });

        group.MapGet("/{accountNumber}", async (string accountNumber, IBankingService bankingService) =>
        {
            var response = await bankingService.GetAccountAsync(accountNumber);
            return Results.Ok(response);
        });

        group.MapPut("/{accountNumber}", async (
            string accountNumber,
            UpdateAccountRequest request,
            IValidator<UpdateAccountRequest> validator,
            IBankingService bankingService) =>
        {
            var validateResult = await validator.ValidateAsync(request);
            if (!validateResult.IsValid)
            {
                var errors = string.Join(" ", validateResult.Errors.Select(e => e.ErrorMessage));
                return Results.BadRequest(ApiResponse<AccountResponse>.FailureResponse(errors));
            }

            var response = await bankingService.UpdateAccountAsync(accountNumber, request);
            return Results.Ok(response);
        });

        group.MapDelete("/delete-account/{accountNumber}", async (string accountNumber, IBankingService bankingService) =>
        {
            var response = await bankingService.DeleteAccountAsync(accountNumber);
            return Results.Ok(response);
        });

        group.MapPost("/activate-account/{accountNumber}", async (string accountNumber, IBankingService bankingService) =>
        {
            var response = await bankingService.ReactivateAccountAsync(accountNumber);
            return Results.Ok(response);
        });

        group.MapGet("/all-accounts", async (IBankingService bankingService) =>
        {
            var response = await bankingService.GetAllAccountAsync();
            return Results.Ok(response);
        });

        group.MapPost("/deposit", async (
            DepositRequest request,
            IValidator<DepositRequest> validator,
            IBankingService bankingService) =>
        {
            var validateResult = await validator.ValidateAsync(request);
            if (!validateResult.IsValid)
            {
                var errors = string.Join(" ", validateResult.Errors.Select(e => e.ErrorMessage));
                return Results.BadRequest(ApiResponse<decimal>.FailureResponse(errors));
            }

            var response = await bankingService.DepositFundAsync(request);
            return Results.Ok(response);
        });

        group.MapPost("/withdraw", async (
            WithdrawRequest request,
            IValidator<WithdrawRequest> validator,
            IBankingService bankingService) =>
        {
            var validateResult = await validator.ValidateAsync(request);
            if (!validateResult.IsValid)
            {
                var errors = string.Join(" ", validateResult.Errors.Select(e => e.ErrorMessage));
                return Results.BadRequest(ApiResponse<decimal>.FailureResponse(errors));
            }

            var response = await bankingService.WithdrawFundAsync(request);
            return Results.Ok(response);
        });

        group.MapPost("/transfer-fund", async (
            TransferRequest request,
            IValidator<TransferRequest> validator,
            IBankingService bankingService) =>
        {
            var validateResult = await validator.ValidateAsync(request);
            if (!validateResult.IsValid)
            {
                var errors = string.Join(" ", validateResult.Errors.Select(e => e.ErrorMessage));
                return Results.BadRequest(ApiResponse<TransferSummary>.FailureResponse(errors));
            }

            var response = await bankingService.TransferFundAsync(request);
            return Results.Ok(response);
        });

        group.MapGet("/balance/{accountNumber}", async (string accountNumber, IBankingService bankingService) =>
        {
            var response = await bankingService.GetBalanceAsync(accountNumber);
            return Results.Ok(response);
        });

        group.MapGet("/bank-name", async (IBankingService bankingService) =>
        {
            var response = await bankingService.GetBankNameAsync();
            return Results.Ok(response);
        });

        group.MapGet("/statement/{accountNumber}", async (
            string accountNumber,
            DateTime? fromDate,
            DateTime? toDate,
            IBankingService bankingService) =>
        {
            var response = await bankingService.GetTransactionsHistoryAsync(accountNumber, fromDate, toDate);
            return Results.Ok(response);
        });
    }
}
