using System.Text.Json;
using Azure.Messaging.EventGrid;
using FCG_Payment.Models;
using FCG_Payment.Services.Interface;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FCG_Payment.Functions;

public class PagamentoEventGridFunction
{
    private readonly IPagamentoService _pagamentoService;
    private readonly IElasticService _elastic;
    private readonly ILogger _logger;

    public PagamentoEventGridFunction(IPagamentoService pagamentoService, IElasticService elastic, ILoggerFactory loggerFactory)
    {
        _pagamentoService = pagamentoService;
        _elastic = elastic;
        _logger = loggerFactory.CreateLogger<PagamentoEventGridFunction>();
    }

    [Function("PagamentoEventGridHandler")]
    public async Task Run([EventGridTrigger] EventGridEvent eventGridEvent)
    {
        _logger.LogInformation("EventGrid event received: {Id} {Type}", eventGridEvent.Id, eventGridEvent.EventType);

        if (eventGridEvent.Data is null) return;
        try
        {
            var json = eventGridEvent.Data.ToString();
            var pagamento = JsonSerializer.Deserialize<Pagamento>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (pagamento == null)
            {
                _logger.LogWarning("Could not deserialize pagamento from event.");
                return;
            }
            await _pagamentoService.CriarPagamentoAsync(pagamento);
            await _elastic.IndexarPagamentoAsync(pagamento);
            _logger.LogInformation("Pagamento persisted and indexed. Id={Id}", pagamento.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing EventGrid pagamento event");
            throw;
        }
    }
}
