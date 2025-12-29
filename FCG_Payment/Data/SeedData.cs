using FCG_Payment.Models;

namespace FCG_Payment.Data
{
    public class SeedData
    {
        public static IEnumerable<Pagamento> GetPagamentos()
        {
            var pagamentos = new List<Pagamento>
            {
                // Pagamentos Aprovados (simulando diversos usuários e métodos)
                new Pagamento { Valor = 349.90m, Data = new DateTime(2025, 1, 10), Metodo = "Cartão Crédito", Status = "Aprovado", UsuarioId = 3, PedidoId = 101 },
                new Pagamento { Valor = 59.90m, Data = new DateTime(2025, 1, 11), Metodo = "PIX", Status = "Aprovado", UsuarioId = 4, PedidoId = 102 },
                new Pagamento { Valor = 79.99m, Data = new DateTime(2025, 1, 12), Metodo = "Boleto", Status = "Aprovado", UsuarioId = 5, PedidoId = 103 },
                new Pagamento { Valor = 129.00m, Data = new DateTime(2025, 1, 13), Metodo = "Cartão Débito", Status = "Aprovado", UsuarioId = 6, PedidoId = 104 },
                new Pagamento { Valor = 200.00m, Data = new DateTime(2025, 1, 14), Metodo = "PIX", Status = "Aprovado", UsuarioId = 7, PedidoId = 105 },

                // Pagamentos Pendentes ou Cancelados
                new Pagamento { Valor = 300.00m, Data = new DateTime(2025, 1, 15), Metodo = "Boleto", Status = "Pendente", UsuarioId = 3, PedidoId = 106 },
                new Pagamento { Valor = 88.90m, Data = new DateTime(2025, 1, 16), Metodo = "Cartão Crédito", Status = "Cancelado", UsuarioId = 8, PedidoId = 107 },
                new Pagamento { Valor = 299.00m, Data = new DateTime(2025, 1, 17), Metodo = "Transferência", Status = "Aprovado", UsuarioId = 9, PedidoId = 108 },
                new Pagamento { Valor = 25.99m, Data = new DateTime(2025, 1, 18), Metodo = "PIX", Status = "Aprovado", UsuarioId = 10, PedidoId = 109 },
                new Pagamento { Valor = 39.50m, Data = new DateTime(2025, 1, 19), Metodo = "Cartão Crédito", Status = "Falhou", UsuarioId = 4, PedidoId = 110 }
            };
            return pagamentos;
        }
    }
}
