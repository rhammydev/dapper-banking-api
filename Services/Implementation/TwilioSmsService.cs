using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using SimpleBankingAPI_V2.Models;
using SimpleBankingAPI_V2.Services.Interface;

namespace SimpleBankingAPI_V2.Services.Implementation;

public class TwilioSmsService : ISmsService
{
    private readonly HttpClient _httpClient;
    private readonly Twilio _twilioSettings;
    private readonly ILogger<TwilioSmsService> _logger;

    public TwilioSmsService(HttpClient httpClient, IOptions<Twilio> twilioSettings, ILogger<TwilioSmsService> logger)
    {
        _httpClient = httpClient;
        _twilioSettings = twilioSettings.Value;
        _logger = logger;
    }
    
    public async Task SendSmsAsync(string recipientPhoneNumber, string message)
    {
        if (string.IsNullOrWhiteSpace(recipientPhoneNumber))
        {
            _logger.LogInformation("Sms sending Cancelled: Recipient Phone Number is empty");
            return;
        }
        if (string.IsNullOrWhiteSpace(_twilioSettings.AccountSid) || string.IsNullOrWhiteSpace(_twilioSettings.AuthToken))
        {
            _logger.LogInformation("Sms sending Cancelled: Account ID and AuthToken is empty");
            return;
        }
        
        var trimmedNumber = recipientPhoneNumber.Trim();
        if (trimmedNumber.StartsWith("0"))
        {
            trimmedNumber = "+234" + trimmedNumber.Substring(1);
        }
        
        var url = $"https://api.twilio.com/2010-04-01/Accounts/{_twilioSettings.AccountSid}/Messages.json";

        var payload = new Dictionary<string, string>()
        {
            { "To", trimmedNumber },
            { "From", _twilioSettings.FromPhoneNumber },
            { "Body", message }
        };

        try
        {
            var authBytes = Encoding.UTF8.GetBytes($"{_twilioSettings.AccountSid}:{_twilioSettings.AuthToken}");
            var base64Auth = Convert.ToBase64String(authBytes);

            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new FormUrlEncodedContent(payload)
            };
            
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", base64Auth);
            
            _logger.LogInformation($"Sending Sms alert to: {trimmedNumber} via twilio...");
            
            var response = await _httpClient.SendAsync(request);
            
            var responseContent = await response.Content.ReadAsStringAsync();
            
            _logger.LogInformation($"<========= Response from twilio =================>\n => {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"Sms sent successfully to : {trimmedNumber} via twilio...");
            }
            else
            {
                _logger.LogInformation($"Failed to send Sms to {trimmedNumber} via twilio: \n status => {response.StatusCode} \n Reason => {response.ReasonPhrase}");
            }
        }
        catch (Exception ex)
        {
           _logger.LogError(ex, $"An error occured while sending Sms via Twilio to {trimmedNumber}");
        }
    }
}