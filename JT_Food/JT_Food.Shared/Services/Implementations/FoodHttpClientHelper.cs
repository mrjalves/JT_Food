using System;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace JT_Food.Shared.Services.Implementations
{
    /// <summary>
    /// Helper compartilhado para resolução de HttpClient, URL efetiva e configuração
    /// nos serviços operacionais do JT_Food, evitando duplicação entre implementações.
    /// </summary>
    internal static class FoodHttpClientHelper
    {
        public static HttpClient ResolverHttpClient(
            HttpClient? httpClient,
            IHttpClientFactory? httpClientFactory = null,
            string clientName = "")
        {
            if (httpClient != null)
            {
                return httpClient;
            }

            if (httpClientFactory != null)
            {
                var created = httpClientFactory.CreateClient(clientName);
                ConfigurarBaseAddressEHeaders(created);
                return created;
            }

            var fallback = new HttpClient();
            ConfigurarBaseAddressEHeaders(fallback);
            return fallback;
        }

        public static void ConfigurarBaseAddressEHeaders(HttpClient client)
        {
            if (client.BaseAddress == null)
            {
                var baseAddress = ObterBaseApiUrl();
                if (Uri.TryCreate(baseAddress, UriKind.Absolute, out var uri))
                {
                    client.BaseAddress = uri;
                }
            }

            if (!client.DefaultRequestHeaders.Contains("X-Client-Config"))
            {
                var configPayload = new JT_Aplicacao.Config.ClientConfigPayload { ClientId = "JT_Food" };
                var json = JsonSerializer.Serialize(configPayload);
                var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
                client.DefaultRequestHeaders.Add("X-Client-Config", encoded);
            }
        }

        public static string ObterUrlEfetiva(HttpClient client, string relativePath)
        {
            if (relativePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                relativePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return relativePath;
            }

            if (!relativePath.StartsWith("/"))
            {
                relativePath = "/" + relativePath;
            }

            if (client.BaseAddress != null)
            {
                return $"{client.BaseAddress.ToString().TrimEnd('/')}{relativePath}";
            }

            return $"{ObterBaseApiUrl().TrimEnd('/')}{relativePath}";
        }

        public static void InjetarHttpClientNaBase<TEntity>(
            JT_Servicos.JTServiceBase<TEntity> service,
            HttpClient client,
            ILogger? logger = null) where TEntity : class, new()
        {
            try
            {
                var field = typeof(JT_Servicos.JTServiceBase<TEntity>)
                    .GetField("_httpClient", BindingFlags.Instance | BindingFlags.NonPublic);
                field?.SetValue(service, client);
            }
            catch (Exception ex)
            {
                logger?.LogDebug(ex, "Não foi possível sincronizar _httpClient na classe base para {Entity}.", typeof(TEntity).Name);
            }
        }

        private static string ObterBaseApiUrl()
        {
            var baseAddress = JT_Aplicacao.Config.Config.Instancia?.Conexao?.BaseApiUrl ?? string.Empty;
            if (string.IsNullOrWhiteSpace(baseAddress))
            {
                baseAddress = JT_Aplicacao.Config.Config.Instancia?.FirebaseConfig?.BaseApiUrl
                           ?? JT_Aplicacao.Config.FirebaseConfig.Instancia?.BaseApiUrl
                           ?? "https://api.jtecsistemas.com.br";
            }
            return baseAddress;
        }
    }
}
