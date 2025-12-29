using FCG_Payment.Models;
using FCG_Payment.Repositories.Interface;
using FCG_Payment.Services.Interface;

namespace FCG_Payment.Services
{
    public class PagamentoService : IPagamentoService
    {
        private readonly IPagamentoRepository _repo;
        public PagamentoService(IPagamentoRepository repo) => _repo = repo;
        public Task<IEnumerable<Pagamento>> ListarPagamentosAsync() => _repo.GetAllAsync();
        public Task<Pagamento?> BuscarPorIdAsync(int id) => _repo.GetByIdAsync(id);
        public Task CriarPagamentoAsync(Pagamento pagamento) => _repo.AddAsync(pagamento);
        public Task AtualizarPagamentoAsync(Pagamento pagamento) => _repo.UpdateAsync(pagamento);
        public Task RemoverPagamentoAsync(int id) => _repo.DeleteAsync(id);
    }
}
