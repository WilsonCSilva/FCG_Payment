using FCG_Payment.Data;
using FCG_Payment.Models;
using FCG_Payment.Repositories.Interface;
using FCG_Payment.Services;
using FCG_Payment.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace FCG_Payment.Repositories
{
    public class PagamentoRepository : IPagamentoRepository
    {
        private readonly PagamentosDbContext _context;
        public PagamentoRepository(PagamentosDbContext context) => _context = context;
        public async Task<IEnumerable<Pagamento>> GetAllAsync() => await _context.Pagamentos.ToListAsync();
        public async Task<Pagamento> GetByIdAsync(int id) => await _context.Pagamentos.FindAsync(id);
        public async Task AddAsync(Pagamento pagamento)
        {
            _context.Pagamentos.Add(pagamento);
            await _context.SaveChangesAsync();
        }
        public async Task UpdateAsync(Pagamento pagamento)
        {
            _context.Pagamentos.Update(pagamento);
            await _context.SaveChangesAsync();
        }
        public async Task DeleteAsync(int id)
        {
            var pagamento = await _context.Pagamentos.FindAsync(id);
            if (pagamento != null)
            {
                _context.Pagamentos.Remove(pagamento);
                await _context.SaveChangesAsync();
            }
        }
        public async Task AddRangeAsync(IEnumerable<Pagamento> pagamentos)
        {
            await _context.Pagamentos.AddRangeAsync(pagamentos);
            await _context.SaveChangesAsync();
        }
    }
}
