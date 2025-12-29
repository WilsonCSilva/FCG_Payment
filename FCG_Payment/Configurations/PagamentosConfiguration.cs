using FCG_Payment.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCG_Payment.Configurations
{
    public class PagamentosConfiguration : IEntityTypeConfiguration<Pagamento>
    {
        public void Configure(EntityTypeBuilder<Pagamento> builder)
        {
            builder.ToTable("Pagamento");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).HasColumnOrder(0).HasColumnType("int").UseIdentityColumn();
            builder.Property(x => x.Valor).HasColumnOrder(1).HasColumnType("decimal(10,2)").IsRequired();
            builder.Property(x => x.Data).HasColumnOrder(2).HasColumnType("datetime").IsRequired();
            builder.Property(x => x.Metodo).HasColumnOrder(3).HasColumnType("varchar(50)").IsRequired();
            builder.Property(x => x.Status).HasColumnOrder(4).HasColumnType("varchar(50)").IsRequired();
            builder.Property(x => x.UsuarioId).HasColumnOrder(5).HasColumnType("integer").IsRequired();
            builder.Property(x => x.PedidoId).HasColumnOrder(6).HasColumnType("integer").IsRequired();
        }
    }
}
