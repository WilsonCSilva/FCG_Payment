using FCG_Payment.Services.Interface;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FCG_Payment.Functions;

public class PagamentoTimerFunction
{
    private readonly IPagamentoService _service;
    private readonly ILogger _logger;

    public PagamentoTimerFunction(IPagamentoService service, ILoggerFactory loggerFactory)
    {
        _service = service;
        _logger = loggerFactory.CreateLogger<PagamentoTimerFunction>();
    }

    // Runs every 5 minutes
    [Function("PagamentoMetricSnapshot")]
    public async Task Run([TimerTrigger("0 */5 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("PagamentoMetricSnapshot triggered at {UtcNow}", DateTime.UtcNow);
        var todos = await _service.ListarPagamentosAsync();
        var total = 0m;
        var count = 0;
        foreach (var p in todos)
        {
            total += p.Valor;
            count++;
        }
        _logger.LogInformation("Total pagamentos: {Count} Soma valores: {Total}", count, total);
    }
}
