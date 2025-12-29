using FCG_Payment.Models;
using Microsoft.EntityFrameworkCore;
using FCG_Payment.Configurations;

namespace FCG_Payment.Data
{
    public class PagamentosDbContext : DbContext
    {
        public PagamentosDbContext(DbContextOptions<PagamentosDbContext> options) : base(options) { }
        public DbSet<Pagamento> Pagamentos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new PagamentosConfiguration());
            base.OnModelCreating(modelBuilder);
        }
    }
}
