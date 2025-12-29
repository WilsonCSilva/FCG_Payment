using Amazon.XRay.Recorder.Core;
using Amazon.XRay.Recorder.Handlers.AwsSdk;
using FCG_Payment.Data;
using FCG_Payment.Models;
using FCG_Payment.Repositories;
using FCG_Payment.Repositories.Interface;
using FCG_Payment.Services;
using FCG_Payment.Services.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Inicializa o X-Ray com as configurações do appsettings.json
AWSXRayRecorder.InitializeInstance(builder.Configuration);
// Registra o rastreamento para todos os clientes AWS
AWSSDKHandler.RegisterXRayForAllServices();

builder.WebHost.UseUrls("http://+:80");

var dbProvider = builder.Configuration["DbProvider"] ?? Environment.GetEnvironmentVariable("DB_PROVIDER") ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("PagamentosDb");

var envName = builder.Environment.EnvironmentName;

if (string.Equals(dbProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
{
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("ConnectionStrings:PagamentosDb is not configured.");

    if (!builder.Environment.IsDevelopment() && connectionString.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production environment cannot use a localhost SQL connection string.");
}

builder.Services.AddDbContext<PagamentosDbContext>(options =>
{
    if (string.Equals(dbProvider, "InMemory", StringComparison.OrdinalIgnoreCase))
    {
        options.UseInMemoryDatabase("PagamentosDb");
        // Adiciona o rastreamento de SQL ao X-Ray
        options.AddXRayInterceptor();
    }
    else
    {
        options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
    }
});

builder.Services.AddScoped<IPagamentoRepository, PagamentoRepository>();
builder.Services.AddScoped<IPagamentoService, PagamentoService>();
builder.Services.AddScoped<IElasticService, ElasticService>();
 
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient();

#region "Swagger"

builder.Services.AddSwaggerGen(options => 
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Fiap Cloud Games (FCG) - Payment Service",
        Description = "Plataforma de venda de jogos digitais. Grupo Tech Challenge 8NETT.",
        Contact = new OpenApiContact()
        {
            Name = "Grupo 149, RMs: 364460, 364901, 362661, 363924, 363080",
            Email = "wilson.carvalhais@gmail.com; rodrigomelos@outlook.com.br; felipe.lima1996@hotmail.com; rafaelhvasconcelos@hotmail.com; bruno_murata@hotmail.com",
        },

        License = new OpenApiLicense()
        {
            Name = "MIT License",
            Url = new Uri("https://opensource.org/licenses/MIT")
        },
        Version = "Fase 4"
    });
});

#endregion

var app = builder.Build();

// O nome "FCG-Payment-API" é como ele aparecerá no console da AWS
app.UseXRay("FCG-Payment-API");

// Global exception logging middleware (simple) to surface root causes of 500s
app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Unhandled Exception] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsJsonAsync(new { error = "Internal Server Error", detail = ex.Message });
        }
    }
});

using (var scope = app.Services.CreateScope())
{
    var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
    var ctx = scope.ServiceProvider.GetRequiredService<PagamentosDbContext>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

    var runMigrations = config.GetValue<bool?>("RunMigrationsOnStartup")
                        ?? (Environment.GetEnvironmentVariable("RUN_MIGRATIONS_ON_STARTUP")?.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false);

    if (ctx.Database.IsRelational())
    {
        try
        {
            // If explicit flag OR Development OR pending migrations exist -> migrate
            var pending = ctx.Database.GetPendingMigrations().ToList();
            if (env.IsDevelopment() || runMigrations || pending.Any())
            {
                Console.WriteLine($"[Startup] Applying migrations (Pending: {pending.Count}). Env={env.EnvironmentName}, RunFlag={runMigrations}");
                ctx.Database.Migrate();
                Console.WriteLine("[Startup] Migrations applied successfully.");
            }
            else
            {
                Console.WriteLine($"[Startup] No pending migrations. Env={env.EnvironmentName}, RunFlag={runMigrations}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Startup Warning] Migration step failed: {ex.Message}");
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Fiap Cloud Games (FCG) v1");
});

// Simple DB connectivity health endpoint
app.MapGet("/health/db", async (PagamentosDbContext ctx) =>
{
    try
    {
        var canConnect = await ctx.Database.CanConnectAsync();
        return canConnect ? Results.Ok(new { status = "Healthy" }) : Results.Problem("Cannot connect to database");
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

// Extended DB health endpoint - also returns migration status & table existence
app.MapGet("/health/db/full", async (PagamentosDbContext ctx) =>
{
    try
    {
        var canConnect = await ctx.Database.CanConnectAsync();
        var applied = ctx.Database.GetAppliedMigrations();
        var pending = ctx.Database.GetPendingMigrations();
        bool hasPagamentoTable = false;
        if (canConnect)
        {
            try
            {
                // Lightweight check for table existence
                await ctx.Database.ExecuteSqlRawAsync("SELECT TOP 1 1 FROM [Pagamento]");
                hasPagamentoTable = true;
            }
            catch { hasPagamentoTable = false; }
        }
        return Results.Ok(new { status = canConnect ? "Healthy" : "Unreachable", pagamentoTable = hasPagamentoTable, appliedMigrations = applied, pendingMigrations = pending });
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

app.MapGet("/api/pagamentos", async (IPagamentoService service) =>
{
    var pagamentos = await service.ListarPagamentosAsync();
    return Results.Ok(pagamentos);
});

app.MapGet("/api/pagamentos/{id}", async (int id, IPagamentoService service) =>
{
    var pagamento = await service.BuscarPorIdAsync(id);
    return pagamento is null ? Results.NotFound() : Results.Ok(pagamento);
});

app.MapPost("/api/pagamentos", async (Pagamento pagamento, IPagamentoService service, IElasticService elasticService) =>
{
    await service.CriarPagamentoAsync(pagamento);
    try
    {
        await elasticService.IndexarPagamentoAsync(pagamento);
    }
    catch (Exception ex)
    {
       Console.WriteLine($"[Elastic Error] Failed to index pagamento {pagamento.Id}: {ex.Message}");
    }
    return Results.Created($"/api/pagamentos/{pagamento.Id}", pagamento);
});

app.MapPost("/api/pagamentos/cadastroEmMassa", async (IPagamentoRepository repo, IElasticService elasticService) =>
{
    try
    {
        var paymentParaCadastrar = SeedData.GetPagamentos().ToList();
        foreach (var payment in paymentParaCadastrar)
        {
            payment.Id = 0; // Ensure identity insert
        }
        await repo.AddRangeAsync(paymentParaCadastrar);

        var indexErrors = new List<object>();
        foreach (var payment in paymentParaCadastrar)
        {
            try
            {
                await elasticService.IndexarPagamentoAsync(payment);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Elastic Error] Failed to index payment {payment.Id}: {ex.Message}");
                indexErrors.Add(new { payment.Id, error = ex.Message });
            }
        }

        return Results.Ok(new
        {
            Mensagem = $"{paymentParaCadastrar.Count} pagamentos registrados com sucesso!",
            IndexacaoErros = indexErrors.Count,
            DetalhesErros = indexErrors
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Bulk Insert Error] {ex.Message}\n{ex.StackTrace}");
        return Results.Problem(title: "Erro ao cadastrar pagamentos em massa", detail: ex.Message, statusCode: 500);
    }
});

app.MapPut("/api/pagamentos/{id}", async (int id, Pagamento pagamento, IPagamentoService service, IElasticService elasticService) =>
{
    if (id != pagamento.Id) return Results.BadRequest();
    await service.AtualizarPagamentoAsync(pagamento);
    try
    {
        await elasticService.AtualizarPagamentoElasticAsync(pagamento);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Elastic Error] Failed to update index for pagamento {pagamento.Id}: {ex.Message}");
    }
    return Results.NoContent();
});

app.MapDelete("/api/pagamentos/{id}", async (int id, IPagamentoService service, IElasticService elasticService) =>
{
    await service.RemoverPagamentoAsync(id);
    try
    {
        await elasticService.RemoverPagamentoElasticAsync(id);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Elastic Error] Failed to remove index for pagamento {id}: {ex.Message}");
    }
    return Results.NoContent();
});

#region "Elasticsearch"

app.MapGet("/api/pagamentos/elastic/quantidadePedidos/{usuarioId}", async (int usuarioId, IElasticService elasticService) =>
{
    var count = await elasticService.ContarPedidosPorUsuarioAsync(usuarioId);
    return Results.Ok(new
    {
        UsuarioId = usuarioId,
        QuantidadePedidos = count
    });
})
.WithTags("Elasticsearch")
.WithOpenApi();

app.MapGet("/api/pagamentos/elastic/mediaPedidosValor/{usuarioId}", async (int usuarioId, IElasticService elasticService) =>
{
    var media = await elasticService.ObterMediaValorPorUsuarioAsync(usuarioId);
    return Results.Ok(new { UsuarioId = usuarioId, MediaValor = media });
})
.WithTags("Elasticsearch")
.WithOpenApi();

#endregion

app.Run();