using FCG_Payment.Models;

namespace FCG_Payment.Repositories.Interface
{
    public interface IPagamentoRepository
    {
        Task<IEnumerable<Pagamento>> GetAllAsync();
        Task<Pagamento> GetByIdAsync(int id);
        Task AddAsync(Pagamento pagamento);
        Task AddRangeAsync(IEnumerable<Pagamento> pagamentos);
        Task UpdateAsync(Pagamento pagamento);
        Task DeleteAsync(int id);
    }
}
