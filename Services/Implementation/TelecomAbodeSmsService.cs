using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using SimpleBankingAPI_V2.Models;
using SimpleBankingAPI_V2.Services.Interface;

namespace SimpleBankingAPI_V2.Services.Implementation;

public class TelecomAbodeSmsService(HttpClient httpClient,IOptions<TelecomAbode> telecomSmsSettings,ILogger<TelecomAbodeSmsService> logger): ISmsService
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly TelecomAbode _telecomSmsSettings = telecomSmsSettings.Value;
    private readonly ILogger<TelecomAbodeSmsService> _logger = logger;
    
     public async Task SendSmsAsync(string recipientNumber, string message)
    {
        if (string.IsNullOrWhiteSpace(recipientNumber))
        {
            _logger.LogInformation("SMS sending cancelled: Recipient phone number is empty");
            return;
        }
        if (string.IsNullOrWhiteSpace(_telecomSmsSettings.BaseUrl) || string.IsNullOrWhiteSpace(_telecomSmsSettings.ApiKey))
        {
            _logger.LogInformation("TelecomAbode SMS sending cancelled : BaseUrl or APIKey is empty");
            return;
        }
        
        var rawNumbers = recipientNumber.Split(new[]{ ',' } ,StringSplitOptions.RemoveEmptyEntries);
        
        var normalizeList = new List<string>();
        
        
        foreach (var num in rawNumbers)
        {
            var cleanPhone = num.Trim();
            
            if (cleanPhone.StartsWith("+234"))
            {
                cleanPhone = "0" + cleanPhone.Substring(4);
            }
            else if (cleanPhone.StartsWith("234"))
            {
                cleanPhone = "0" + cleanPhone.Substring(3);
            }
            else if (cleanPhone.StartsWith("+"))
            {
                cleanPhone = cleanPhone.Substring(1);
            }
            if (!string.IsNullOrWhiteSpace(cleanPhone) &&
                !normalizeList.Contains(cleanPhone, StringComparer.Ordinal))
            {
                normalizeList.Add(cleanPhone);
            }
        }
        
        if (normalizeList.Count == 0)
        {
            _logger.LogInformation("TelecomAbode SMS sending cancelled : Recipient phone number is empty");
            return;
        }

        AddFallbackRecipientWhenRequired(normalizeList);
        
        var bulkTo = string.Join(",", normalizeList);

        var reqPayload = new Dictionary<string, string>()
        {
            { "subject", _telecomSmsSettings.Subject },
            { "bulkPhones", bulkTo },
            { "message", message }
        };
        
        
        try
        {
            
            var content = new FormUrlEncodedContent(reqPayload);
            
            var request = new HttpRequestMessage(HttpMethod.Post, _telecomSmsSettings.BaseUrl)
            {
                Content = content
            };
            
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _telecomSmsSettings.ApiKey);
            request.Headers.Add("Accept", "application/json");
            
            _logger.LogInformation($"Sending SMS alert to {bulkTo}  via TelecomAbode..");
            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            
            _logger.LogInformation($"<==Raw Response From TelecomAbode==>\n {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"SMS sent successfully to {bulkTo} via TelecomAbode..");
            }
            else _logger.LogInformation($"Failed to send sms to {bulkTo} via TelecomAbode. Status {response.StatusCode}..");


        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"An error occurred while sending SMS via TelecomAbode to {bulkTo}");
        }
    }

    private void AddFallbackRecipientWhenRequired(List<string> recipients)
    {
        if (recipients.Count != 1 || string.IsNullOrWhiteSpace(_telecomSmsSettings.FallbackRecipient))
        {
            return;
        }

        var fallbackRecipient = NormalizePhoneNumber(_telecomSmsSettings.FallbackRecipient);
        if (!string.IsNullOrWhiteSpace(fallbackRecipient) &&
            !recipients.Contains(fallbackRecipient, StringComparer.Ordinal))
        {
            recipients.Add(fallbackRecipient);
        }
    }

    private static string NormalizePhoneNumber(string number)
    {
        var cleanPhone = number.Trim();
        if (cleanPhone.StartsWith("+234", StringComparison.Ordinal))
        {
            return "0" + cleanPhone[4..];
        }

        if (cleanPhone.StartsWith("234", StringComparison.Ordinal))
        {
            return "0" + cleanPhone[3..];
        }

        if (cleanPhone.StartsWith("+", StringComparison.Ordinal))
        {
            return cleanPhone[1..];
        }

        return cleanPhone;
    }
}
