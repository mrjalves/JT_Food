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
    public class FoodCaixaService : JT_Servicos.Restaurante.CaixaService
    {
        private readonly HttpClient _client;
        private readonly ILogger<FoodCaixaService>? _logger;
        private readonly ConcurrentDictionary<int, MCaixa> _cacheCaixas = new();

        public FoodCaixaService(
            HttpClient? httpClient = null,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<FoodCaixaService>? logger = null) : base()
        {
            _logger = logger;
            _client = FoodHttpClientHelper.ResolverHttpClient(httpClient, httpClientFactory);
            FoodHttpClientHelper.InjetarHttpClientNaBase(this, _client, _logger);
        }

        private string ObterUrlEfetiva(string relativePath) =>
            FoodHttpClientHelper.ObterUrlEfetiva(_client, relativePath);

        public override async Task<List<MCaixa>> GetAll()
        {
            var resultado = new List<MCaixa>();

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva(GetApiRoute());
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var remotos = await response.Content.ReadFromJsonAsync<List<MCaixa>>();
                        if (remotos != null && remotos.Any())
                        {
                            resultado.AddRange(remotos);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodCaixaService GetAll Error]: {ex.Message}");
                }
            }
            else
            {
                try
                {
                    var baseList = await base.GetAll();
                    if (baseList != null && baseList.Any())
                    {
                        resultado.AddRange(baseList);
                    }
                }
                catch { }
            }

            return resultado;
        }

        public override async Task<MCaixa?> GetById(int id)
        {
            if (_cacheCaixas.TryGetValue(id, out var local))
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
                        var remoto = await response.Content.ReadFromJsonAsync<MCaixa>();
                        if (remoto != null)
                        {
                            _cacheCaixas[id] = remoto;
                            return remoto;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodCaixaService GetById Error]: {ex.Message}");
                }
                return null;
            }

            return await base.GetById(id);
        }

        public override async Task<bool> Save(MCaixa entity)
        {
            var saveId = await SaveAsync(entity);
            return saveId > 0;
        }

        public override async Task<int> SaveAsync(MCaixa entity)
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
                            var created = await response.Content.ReadFromJsonAsync<MCaixa>();
                            if (created != null && created.Id > 0)
                            {
                                entity.Id = created.Id;
                                _cacheCaixas[entity.Id] = entity;
                                return created.Id;
                            }
                            if (entity.Id > 0)
                            {
                                _cacheCaixas[entity.Id] = entity;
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
                            _cacheCaixas[entity.Id] = entity;
                            return entity.Id;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodCaixaService SaveAsync Error]: {ex.Message}");
                }
                return 0;
            }

            try
            {
                var baseResult = await base.SaveAsync(entity);
                if (baseResult > 0)
                {
                    if (entity.Id <= 0) entity.Id = baseResult;
                    _cacheCaixas[entity.Id] = entity;
                    return baseResult;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FoodCaixaService SaveAsync Base Error]: {ex.Message}");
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
                        _cacheCaixas.TryRemove(id, out _);
                        return true;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodCaixaService Delete Error]: {ex.Message}");
                    return false;
                }
            }

            var deleted = await base.Delete(id);
            if (deleted)
            {
                _cacheCaixas.TryRemove(id, out _);
            }
            return deleted;
        }
    }

    public class FoodMovimentacaoCaixaService : JT_Servicos.Restaurante.MovimentacaoCaixaService
    {
        private readonly HttpClient _client;
        private readonly ILogger<FoodMovimentacaoCaixaService>? _logger;
        private readonly ConcurrentDictionary<int, MMovimentacaoCaixa> _cacheMovimentacoes = new();

        public FoodMovimentacaoCaixaService(
            HttpClient? httpClient = null,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<FoodMovimentacaoCaixaService>? logger = null) : base()
        {
            _logger = logger;
            _client = FoodHttpClientHelper.ResolverHttpClient(httpClient, httpClientFactory);
            FoodHttpClientHelper.InjetarHttpClientNaBase(this, _client, _logger);
        }

        private string ObterUrlEfetiva(string relativePath) =>
            FoodHttpClientHelper.ObterUrlEfetiva(_client, relativePath);

        public override async Task<List<MMovimentacaoCaixa>> GetAll()
        {
            var resultado = new List<MMovimentacaoCaixa>();

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva(GetApiRoute());
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var remotos = await response.Content.ReadFromJsonAsync<List<MMovimentacaoCaixa>>();
                        if (remotos != null && remotos.Any())
                        {
                            resultado.AddRange(remotos);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodMovimentacaoCaixaService GetAll Error]: {ex.Message}");
                }
            }
            else
            {
                try
                {
                    var baseList = await base.GetAll();
                    if (baseList != null && baseList.Any())
                    {
                        resultado.AddRange(baseList);
                    }
                }
                catch { }
            }

            return resultado;
        }

        public override async Task<MMovimentacaoCaixa?> GetById(int id)
        {
            if (_cacheMovimentacoes.TryGetValue(id, out var local))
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
                        var remoto = await response.Content.ReadFromJsonAsync<MMovimentacaoCaixa>();
                        if (remoto != null)
                        {
                            _cacheMovimentacoes[id] = remoto;
                            return remoto;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodMovimentacaoCaixaService GetById Error]: {ex.Message}");
                }
                return null;
            }

            return await base.GetById(id);
        }

        public override async Task<bool> Save(MMovimentacaoCaixa entity)
        {
            var saveId = await SaveAsync(entity);
            return saveId > 0;
        }

        public override async Task<int> SaveAsync(MMovimentacaoCaixa entity)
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
                            var created = await response.Content.ReadFromJsonAsync<MMovimentacaoCaixa>();
                            if (created != null && created.Id > 0)
                            {
                                entity.Id = created.Id;
                                _cacheMovimentacoes[entity.Id] = entity;
                                return created.Id;
                            }
                            if (entity.Id > 0)
                            {
                                _cacheMovimentacoes[entity.Id] = entity;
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
                            _cacheMovimentacoes[entity.Id] = entity;
                            return entity.Id;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodMovimentacaoCaixaService SaveAsync Error]: {ex.Message}");
                }
                return 0;
            }

            try
            {
                var baseResult = await base.SaveAsync(entity);
                if (baseResult > 0)
                {
                    if (entity.Id <= 0) entity.Id = baseResult;
                    _cacheMovimentacoes[entity.Id] = entity;
                    return baseResult;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FoodMovimentacaoCaixaService SaveAsync Base Error]: {ex.Message}");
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
                        _cacheMovimentacoes.TryRemove(id, out _);
                        return true;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodMovimentacaoCaixaService Delete Error]: {ex.Message}");
                    return false;
                }
            }

            var deleted = await base.Delete(id);
            if (deleted)
            {
                _cacheMovimentacoes.TryRemove(id, out _);
            }
            return deleted;
        }
    }
}
