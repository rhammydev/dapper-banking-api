namespace SimpleBankingAPI_V2.Utilities;

public static class SmsUtils
{
    public static string GetWelcomeSms(string customerName, string accountNumber, decimal openingBalance)
    {
        return $"Welcome {customerName}! Your Prestige Banking account has been created. Acct No: {accountNumber}. Balance: ₦{openingBalance:N2}.";
    }

    public static string GetDepositSms(string accountNumber, decimal amount, decimal newBalance, string reference)
    {
        return $"Credit Alert!\nAcct: {accountNumber}\nAmt: ₦{amount:N2}\nBal: ₦{newBalance:N2}\nRef: {reference}";
    }

    public static string GetWithdrawalSms(string accountNumber, decimal amount, decimal newBalance, string reference)
    {
        return $"Debit Alert!\nAcct: {accountNumber}\nAmt: ₦{amount:N2}\nBal: ₦{newBalance:N2}\nRef: {reference}";
    }

    public static string GetTransferDebitSms(string senderAccountNumber, decimal amount, decimal senderNewBalance, string reference)
    {
        return $"Debit Alert! [Transfer]\nAcct: {senderAccountNumber}\nAmt: ₦{amount:N2}\nBal: ₦{senderNewBalance:N2}\nRef: {reference}";
    }

    public static string GetTransferCreditSms(string receiverAccountNumber, decimal amount, decimal receiverNewBalance, string reference)
    {
        return $"Credit Alert! [Transfer]\nAcct: {receiverAccountNumber}\nAmt: ₦{amount:N2}\nBal: ₦{receiverNewBalance:N2}\nRef: {reference}";
    }

    public static string GetBalanceEnquirySms(string accountNumber, decimal currentBalance)
    {
        return $"Balance Enquiry Alert!\nAcct: {accountNumber}\nBal: ₦{currentBalance:N2}";
    }
}