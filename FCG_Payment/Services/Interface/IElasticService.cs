using FCG_Payment.Models;

namespace FCG_Payment.Services.Interface
{
    public interface IElasticService
    {
        Task<long> ContarPedidosPorUsuarioAsync(int usuarioId);
        Task<decimal> ObterMediaValorPorUsuarioAsync(int usuarioId);
        Task IndexarPagamentoAsync(Pagamento pagamento);
        Task AtualizarPagamentoElasticAsync(Pagamento pagamento);
        Task RemoverPagamentoElasticAsync(int pagamentoId);
    }
}