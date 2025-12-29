using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using FCG_Payment.Data;
using Microsoft.EntityFrameworkCore;
using FCG_Payment.Repositories;
using FCG_Payment.Repositories.Interface;
using FCG_Payment.Services;
using FCG_Payment.Services.Interface;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        var env = Environment.GetEnvironmentVariable("AZURE_FUNCTIONS_ENVIRONMENT")
                   ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                   ?? "Production";

        var cs = Environment.GetEnvironmentVariable("SqlConnection");

        if (string.IsNullOrWhiteSpace(cs))
        {
            if (env.Equals("Development", StringComparison.OrdinalIgnoreCase))
            {
                cs = "Server=localhost,1433;Database=FCG_Payment;User Id=sa;Password=qwe123!@#A;Encrypt=False;TrustServerCertificate=True";
                Console.WriteLine("[Warning] Using local development SQL connection string fallback.");
            }
            else
            {
                throw new InvalidOperationException("Environment variable 'SqlConnection' is not configured.");
            }
        }

        if (!env.Equals("Development", StringComparison.OrdinalIgnoreCase) && cs.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("'SqlConnection' points to localhost in a non-development environment. Configure an Azure SQL connection string.");
        }

        services.AddDbContext<PagamentosDbContext>(o =>
            o.UseSqlServer(cs, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IPagamentoRepository, PagamentoRepository>();
        services.AddScoped<IPagamentoService, PagamentoService>();
        services.AddScoped<IElasticService, ElasticService>();
        services.AddHttpClient();
    })
    .Build();

await host.RunAsync();
