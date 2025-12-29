using FCG_Payment.Models;

namespace FCG_Payment.Services.Interface
{
    public interface IPagamentoService
    {
        Task<IEnumerable<Pagamento>> ListarPagamentosAsync();
        Task<Pagamento> BuscarPorIdAsync(int id);
        Task CriarPagamentoAsync(Pagamento pagamento);
        Task AtualizarPagamentoAsync(Pagamento pagamento);
        Task RemoverPagamentoAsync(int id);
    }
}
