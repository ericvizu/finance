using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json.Serialization;
using Finance.Data;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.CreditCards;
using Finance.Features.SavingsGoals;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.Imports;
using Finance.Features.Installments;
using Finance.Features.Invoices;
using Finance.Features.Payslips;
using Finance.Features.RecurringExpenses;
using Finance.Features.Refunds;
using Finance.Features.RecurringIncomes;
using Finance.Features.RecurringTransfers;
using Finance.Features.Salaries;
using Finance.Features.Summary;
using Finance.Features.Transactions;
using Finance.Features.QuickEntry;
using Finance.Features.Shortcuts;
using Finance.Features.Tags;
using Finance.Features.Telegram;
using Finance.Features.Transfers;
using Finance.Features.Users;
using Finance.Shared;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace Finance;

public class Program
{
    private const string FrontendCorsPolicy = "Frontend";

    public static void Main(string[] args)
    {
        // Initializes the web application builder, loading appsettings.json and environment variables
        var builder = WebApplication.CreateBuilder(args);
        
        // --- 1. AUTHENTICATION ---
        // Secrets come from user-secrets (Development) or environment variables, never from appsettings.json
        var jwtSettings = builder.Configuration.GetSection("JwtSettings");
        var jwtSecret = jwtSettings["Secret"];
        if (string.IsNullOrWhiteSpace(jwtSecret))
        {
            throw new InvalidOperationException(
                "JwtSettings:Secret is not configured. Set it with user-secrets or the JwtSettings__Secret environment variable.");
        }
        var key = Encoding.ASCII.GetBytes(jwtSecret);
        
        builder.Services.AddAuthentication(x =>
            {
                x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(x =>
            {
                x.RequireHttpsMetadata = false; // Mude para true em produção
                x.SaveToken = true;
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero // Remove o atraso padrão de 5min do token
                };
            });

        builder.Services.AddAuthorization();
        
        // 1. Swagger/OpenAPI Setup
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddControllers()
            // Enums are read and written as text in JSON ("Expense" instead of 0)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            // Adds the "Authorize" button: paste the token from POST /api/User/login once
            // and every protected endpoint is called with "Authorization: Bearer <token>"
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the token returned by POST /api/User/login"
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        // Error handling: exceptions become ProblemDetails responses
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        // CORS: lets the frontend (a different origin/port) call the API from the browser
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        builder.Services.AddCors(options =>
        {
            options.AddPolicy(FrontendCorsPolicy, policy => policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                // Lets the browser send the refresh token cookie (fetch with credentials: "include").
                // Only allowed together with explicit origins, never with AllowAnyOrigin
                .AllowCredentials());
        });

        // Retrieves the connection string from appsettings.json
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not configured. Set it with user-secrets or the ConnectionStrings__DefaultConnection environment variable.");
        }

        // Registers the AppDbContext with the Npgsql provider for PostgreSQL
        // The interceptor marks the Telegram summary as changed after saves that move money
        builder.Services.AddScoped<TelegramSummaryChangeInterceptor>();
        builder.Services.AddDbContext<AppDbContext>((services, options) =>
            options.UseNpgsql(connectionString)
                .AddInterceptors(services.GetRequiredService<TelegramSummaryChangeInterceptor>()));
            
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ITokenService, TokenService>();
        builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        
        builder.Services.AddScoped<IAccountRepository, AccountRepository>();
        builder.Services.AddScoped<IAccountService, AccountService>();
        
        builder.Services.AddScoped<ISalaryRepository, SalaryRepository>();
        builder.Services.AddScoped<ISalaryService, SalaryService>();

        builder.Services.AddScoped<IPayslipRepository, PayslipRepository>();
        builder.Services.AddScoped<IPayslipService, PayslipService>();

        builder.Services.AddScoped<IRecurringIncomeRepository, RecurringIncomeRepository>();
        builder.Services.AddScoped<IRecurringIncomeService, RecurringIncomeService>();
        // Clock of the recurring income generation (replaced by a fixed one in the tests)
        builder.Services.AddSingleton(TimeProvider.System);
        
        builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();
        builder.Services.AddScoped<IExpenseService, ExpenseService>();

        builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<ITagRepository, TagRepository>();
        builder.Services.AddScoped<ITagService, TagService>();
        builder.Services.AddScoped<IShortcutRepository, ShortcutRepository>();
        builder.Services.AddScoped<IShortcutService, ShortcutService>();
        builder.Services.AddScoped<IQuickEntryService, QuickEntryService>();

        // Telegram bot: off without Telegram:BotToken. The token goes in the URL of each call, so this client logs no requests
        builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection(TelegramOptions.Section));
        builder.Services.AddHttpClient<ITelegramBotClient, TelegramBotClient>((services, client) =>
            {
                client.BaseAddress = new Uri(services.GetRequiredService<IOptions<TelegramOptions>>().Value.ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60); // longer than the long polling wait
            })
            .RemoveAllLoggers();
        builder.Services.AddScoped<ITelegramLinkRepository, TelegramLinkRepository>();
        builder.Services.AddScoped<ITelegramLinkService, TelegramLinkService>();
        builder.Services.AddScoped<TelegramSummaryBuilder>();
        builder.Services.AddScoped<TelegramSummaryRefresher>();
        builder.Services.AddScoped<TelegramUpdateHandler>();
        builder.Services.AddSingleton<TelegramPendingEntries>();
        builder.Services.AddHostedService<TelegramBotService>();

        builder.Services.AddScoped<IIncomeRepository, IncomeRepository>();
        builder.Services.AddScoped<IIncomeService, IncomeService>();

        builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
        builder.Services.AddScoped<ITransactionService, TransactionService>();

        builder.Services.AddScoped<ITransferRepository, TransferRepository>();
        builder.Services.AddScoped<ITransferService, TransferService>();

        builder.Services.AddScoped<ICreditCardRepository, CreditCardRepository>();
        builder.Services.AddScoped<ICreditCardService, CreditCardService>();
        builder.Services.AddScoped<ISavingsGoalRepository, SavingsGoalRepository>();
        builder.Services.AddScoped<ISavingsGoalService, SavingsGoalService>();

        builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        builder.Services.AddScoped<IInvoiceService, InvoiceService>();
        builder.Services.AddScoped<IInvoicePeriodService, InvoicePeriodService>();
        builder.Services.AddScoped<IInstallmentRepository, InstallmentRepository>();
        builder.Services.AddScoped<IInstallmentService, InstallmentService>();
        builder.Services.AddScoped<IRecurringExpenseRepository, RecurringExpenseRepository>();
        builder.Services.AddScoped<IRecurringExpenseService, RecurringExpenseService>();
        builder.Services.AddScoped<IRecurringTransferRepository, RecurringTransferRepository>();
        builder.Services.AddScoped<IRecurringTransferService, RecurringTransferService>();
        builder.Services.AddScoped<IRefundService, RefundService>();

        builder.Services.AddScoped<ISummaryService, SummaryService>();
        builder.Services.AddScoped<IProjectionService, ProjectionService>();
        builder.Services.AddScoped<IImportService, ImportService>();
                
        // Builds the application
        var app = builder.Build();

        // In the container (Database__MigrateOnStartup=true) the database is created/updated on startup;
        // locally it stays off and migrations keep running with "dotnet ef database update"
        if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
        }

        // --- HTTP REQUEST PIPELINE ---
        // Catches exceptions from everything registered after it and runs GlobalExceptionHandler
        app.UseExceptionHandler();

        // 2. Enable Swagger UI in Development
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(); // This enables the /swagger page
        }
        
        // CORS must run before authentication so preflight (OPTIONS) requests aren't rejected
        app.UseCors(FrontendCorsPolicy);

        // Authentication
        app.UseAuthentication();
        app.UseAuthorization();

        // Maps controller routes so the API knows which code to execute for specific URLs
        app.MapControllers();

        // Starts the application and listens for requests
        app.Run();
    }
}