using FluentValidation;
using SimpleBankingAPI_V2.Data;
using SimpleBankingAPI_V2.Models;
using SimpleBankingAPI_V2.Repository.Implementation;
using SimpleBankingAPI_V2.Repository.Interface;
using SimpleBankingAPI_V2.Services.Implementation;
using SimpleBankingAPI_V2.Services.Interface;
using SimpleBankingAPI_V2.Validators;

namespace SimpleBankingAPI_V2.Extensions;

public static class ServiceExtension
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOpenApi();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        //services.AddDbContext<BankingDbContext>(options =>
          //  options.UseSqlServer(configuration.GetConnectionString("BankingV2Connection")));
        
        services.AddScoped<IDbConnectionFactory, SqlConnectionFactory>();

        services.Configure<SmtpMail>(configuration.GetSection("SmtpMail"));
        services.Configure<Twilio>(configuration.GetSection("SmsSettings:Twilio"));
        services.Configure<TelecomAbode>(configuration.GetSection("SmsSettings:TelecomAbode"));

        var smsProvider = configuration["SmsSettings:Provider"];
        if (!string.IsNullOrWhiteSpace(smsProvider) &&
            smsProvider.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<ISmsService, TwilioSmsService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
            });
        }
        else if (!string.IsNullOrWhiteSpace(smsProvider) &&
                 smsProvider.Equals("TelecomAbode", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<ISmsService, TelecomAbodeSmsService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
            });
        }
        else
        {
            services.AddSingleton<ISmsService, NullSmsService>();
        }

        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IBankingRepository, BankingRepository>();
        services.AddScoped<IBankingService, BankingService>();
        services.AddValidatorsFromAssemblyContaining<CreateAccountRequestValidator>();

        return services;
    }
}
