using FCG_Payment.Services.Interface;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using FCG_Payment.Models;

namespace FCG_Payment.Services
{
    public class ElasticService : IElasticService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly string _elasticUri;

        // Índice usado para pagamentos
        private const string IndexName = "fcg-pagamentos";

        public ElasticService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClient = httpClientFactory.CreateClient();
            _configuration = configuration;
            _elasticUri = _configuration.GetValue<string>("Elasticsearch:Uri") ?? "http://68.221.184.125:9200";
        }

        public async Task<long> ContarPedidosPorUsuarioAsync(int usuarioId)
        {
            var url = $"{_elasticUri}/{IndexName}/_search";

            Console.WriteLine($"[ElasticService] ContarPedidos URL: {url}");

            var query = new
            {
                query = new
                {
                    term = new { usuarioId = usuarioId }
                },
                size = 0
            };

            var json = JsonSerializer.Serialize(query);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();

            using (JsonDocument document = JsonDocument.Parse(responseJson))
            {
                var hits = document.RootElement.GetProperty("hits");
                if (hits.TryGetProperty("total", out var totalElement))
                {
                    if (totalElement.TryGetProperty("value", out var valueElement))
                        return valueElement.GetInt64();
                    else if (totalElement.ValueKind == JsonValueKind.Number)
                        return totalElement.GetInt64();
                }
                return 0;
            }
        }

        public async Task<decimal> ObterMediaValorPorUsuarioAsync(int usuarioId)
        {
            var url = $"{_elasticUri}/{IndexName}/_search";

            Console.WriteLine($"[ElasticService] MediaValor URL: {url}");

            var query = new
            {
                query = new
                {
                    term = new { usuarioId = usuarioId }
                },
                aggs = new
                {
                    media_valor_pagamento = new
                    {
                        avg = new { field = "valor" }
                    }
                },
                size = 0
            };

            var json = JsonSerializer.Serialize(query);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();

            using (JsonDocument document = JsonDocument.Parse(responseJson))
            {
                if (document.RootElement.TryGetProperty("aggregations", out var aggs) &&
                    aggs.TryGetProperty("media_valor_pagamento", out var mediaAggregation) &&
                    mediaAggregation.TryGetProperty("value", out var valueElement) &&
                    valueElement.ValueKind == JsonValueKind.Number)
                {
                    return valueElement.GetDecimal();
                }

                return 0m;
            }
        }

        public async Task IndexarPagamentoAsync(Pagamento pagamento)
        {
            var url = $"{_elasticUri}/{IndexName}/_doc/{pagamento.Id}";
            var json = JsonSerializer.Serialize(new
            {
                usuarioId = pagamento.UsuarioId,
                valor = pagamento.Valor,
                data = pagamento.Data.ToString("yyyy-MM-ddTHH:mm:ss")
            });
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(url, content);
            response.EnsureSuccessStatusCode();
        }

        public async Task AtualizarPagamentoElasticAsync(Pagamento pagamento)
        {
            await IndexarPagamentoAsync(pagamento);
        }

        public async Task RemoverPagamentoElasticAsync(int pagamentoId)
        {
            var url = $"{_elasticUri}/{IndexName}/_doc/{pagamentoId}";
            var response = await _httpClient.DeleteAsync(url);
            if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
                response.EnsureSuccessStatusCode();
        }
    }
}
