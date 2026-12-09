using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using JT_Classes.Restaurante;
using Microsoft.Extensions.Logging;

namespace JT_Food.Shared.Services.Implementations
{
    public class FoodComandaService : JT_Servicos.Restaurante.ComandaService
    {
        private readonly HttpClient _client;
        private readonly ILogger<FoodComandaService>? _logger;
        private readonly ConcurrentDictionary<int, Comanda> _cacheComandas = new();

        public FoodComandaService(
            HttpClient? httpClient = null,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<FoodComandaService>? logger = null) : base(httpClient)
        {
            _logger = logger;
            _client = FoodHttpClientHelper.ResolverHttpClient(httpClient, httpClientFactory);
            FoodHttpClientHelper.InjetarHttpClientNaBase(this, _client, _logger);
        }

        private string ObterUrlEfetiva(string relativePath) =>
            FoodHttpClientHelper.ObterUrlEfetiva(_client, relativePath);

        public override async Task<List<Comanda>> GetAll()
        {
            var resultado = new Dictionary<int, Comanda>();

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva(GetApiRoute());
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var remotos = await response.Content.ReadFromJsonAsync<List<Comanda>>();
                        if (remotos != null)
                        {
                            foreach (var r in remotos.Where(c => c.Id > 0))
                            {
                                resultado[r.Id] = r;
                                _cacheComandas[r.Id] = r;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Erro ao obter comandas via API.");
                }
            }
            else
            {
                try
                {
                    var baseList = await base.GetAll();
                    if (baseList != null)
                    {
                        foreach (var b in baseList.Where(c => c.Id > 0))
                        {
                            resultado[b.Id] = b;
                            _cacheComandas[b.Id] = b;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Erro ao obter comandas via serviço base.");
                }
            }

            return resultado.Values.OrderByDescending(c => c.DataAbertura).ToList();
        }

        public override async Task<Comanda?> GetById(int id)
        {
            if (_cacheComandas.TryGetValue(id, out var local))
            {
                return local;
            }

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva($"{GetApiRoute()}/{id}");
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var remoto = await response.Content.ReadFromJsonAsync<Comanda>();
                        if (remoto != null)
                        {
                            _cacheComandas[id] = remoto;
                            return remoto;
                        }
                    }
                }
                catch { }
                return null;
            }

            try
            {
                var baseItem = await base.GetById(id);
                if (baseItem != null)
                {
                    _cacheComandas[id] = baseItem;
                    return baseItem;
                }
            }
            catch { }

            return null;
        }

        public override async Task<bool> Save(Comanda entity)
        {
            var id = await SaveAsync(entity);
            return id > 0;
        }

        public override async Task<int> SaveAsync(Comanda entity)
        {
            bool isNew = entity.Id <= 0;

            if (IsApiMode)
            {
                try
                {
                    if (isNew)
                    {
                        var url = ObterUrlEfetiva(GetApiRoute());
                        var response = await _client.PostAsJsonAsync(url, entity);
                        if (response.IsSuccessStatusCode)
                        {
                            var created = await response.Content.ReadFromJsonAsync<Comanda>();
                            if (created != null && created.Id > 0)
                            {
                                entity.Id = created.Id;
                                _cacheComandas[entity.Id] = entity;
                                return created.Id;
                            }
                            if (entity.Id > 0)
                            {
                                _cacheComandas[entity.Id] = entity;
                                return entity.Id;
                            }
                        }
                    }
                    else
                    {
                        var url = ObterUrlEfetiva($"{GetApiRoute()}/{entity.Id}");
                        var response = await _client.PutAsJsonAsync(url, entity);
                        if (response.IsSuccessStatusCode)
                        {
                            _cacheComandas[entity.Id] = entity;
                            return entity.Id;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Erro ao salvar comanda via API.");
                }
                return 0;
            }

            try
            {
                var baseResult = await base.SaveAsync(entity);
                if (baseResult > 0)
                {
                    if (entity.Id <= 0) entity.Id = baseResult;
                    _cacheComandas[entity.Id] = entity;
                    return baseResult;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Erro ao salvar comanda via serviço base.");
            }

            return 0;
        }

        public override async Task<bool> Delete(int id)
        {
            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva($"{GetApiRoute()}/{id}");
                    var response = await _client.DeleteAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        _cacheComandas.TryRemove(id, out _);
                        return true;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Erro ao excluir comanda {ComandaId} via API.", id);
                    return false;
                }
            }

            try
            {
                var deleted = await base.Delete(id);
                if (deleted)
                {
                    _cacheComandas.TryRemove(id, out _);
                }
                return deleted;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Erro ao excluir comanda {ComandaId} via serviço base.", id);
                return false;
            }
        }
    }
}
