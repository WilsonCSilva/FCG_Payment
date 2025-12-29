namespace FCG_Payment.Models
{
    public class Pagamento
    {
        public int Id { get; set; }
        public decimal Valor { get; set; }
        public DateTime Data { get; set; }
        public string Metodo { get; set; }
        public string Status { get; set; }
        public int UsuarioId { get; set; }
        public int PedidoId { get; set; }
    }
}
