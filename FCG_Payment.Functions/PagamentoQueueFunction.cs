using FCG_Payment.Services.Interface;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FCG_Payment.Functions;

public class PagamentoQueueFunction
{
    private readonly IPagamentoService _pagamentoService;
    private readonly IElasticService _elastic;
    private readonly ILogger _logger;

    public PagamentoQueueFunction(IPagamentoService pagamentoService, IElasticService elastic, ILoggerFactory loggerFactory)
    {
        _pagamentoService = pagamentoService;
        _elastic = elastic;
        _logger = loggerFactory.CreateLogger<PagamentoQueueFunction>();
    }

    [Function("PagamentoQueueProcessor")]
    public async Task Run([QueueTrigger("pagamentos-pendentes", Connection = "AzureWebJobsStorage")] string queueMessage)
    {
        _logger.LogInformation("Queue message received: {Message}", queueMessage);
        try
        {
            var pagamento = System.Text.Json.JsonSerializer.Deserialize<FCG_Payment.Models.Pagamento>(queueMessage);
            if (pagamento == null)
            {
                _logger.LogWarning("Invalid pagamento payload");
                return;
            }
            await _pagamentoService.CriarPagamentoAsync(pagamento);
            await _elastic.IndexarPagamentoAsync(pagamento);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing queue message");
            throw;
        }
    }
}
