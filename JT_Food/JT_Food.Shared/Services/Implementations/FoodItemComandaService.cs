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
    public class FoodItemComandaService : JT_Servicos.Restaurante.ItemComandaService
    {
        private readonly HttpClient _client;
        private readonly ILogger<FoodItemComandaService>? _logger;
        private readonly ConcurrentDictionary<int, MItemComanda> _cacheItens = new();

        public FoodItemComandaService(
            HttpClient? httpClient = null,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<FoodItemComandaService>? logger = null) : base(httpClient)
        {
            _logger = logger;
            _client = FoodHttpClientHelper.ResolverHttpClient(httpClient, httpClientFactory);
            FoodHttpClientHelper.InjetarHttpClientNaBase(this, _client, _logger);
        }

        private string ObterUrlEfetiva(string relativePath) =>
            FoodHttpClientHelper.ObterUrlEfetiva(_client, relativePath);

        public override async Task<List<MItemComanda>> GetAll()
        {
            var resultado = new Dictionary<int, MItemComanda>();

            // 1. Tentar obter da API
            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva(GetApiRoute());
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var apiItens = await response.Content.ReadFromJsonAsync<List<MItemComanda>>();
                        if (apiItens != null)
                        {
                            foreach (var item in apiItens)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheItens[item.Id] = item;
                                }
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine($"[FoodItemComandaService GetAll API Status]: {response.StatusCode}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodItemComandaService GetAll API Error]: {ex.Message}");
                }

                // Fallback para base.GetAll() se a API não retornou itens (ex: 401 sem token ou offline)
                if (resultado.Count == 0)
                {
                    try
                    {
                        var baseItens = await base.GetAll();
                        if (baseItens != null)
                        {
                            foreach (var item in baseItens)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheItens[item.Id] = item;
                                }
                            }
                        }
                    }
                    catch (Exception exBase)
                    {
                        Console.WriteLine($"[FoodItemComandaService GetAll Base Fallback Error]: {exBase.Message}");
                    }
                }

                // Fallback para banco direto se a API e base não retornaram itens ou falhou (apenas quando não executando no WebAssembly do browser)
                if (!OperatingSystem.IsBrowser() && resultado.Count == 0 && !string.IsNullOrWhiteSpace(JT_Aplicacao.Config.Config.Instancia?.Conexao?.StringConexao))
                {
                    try
                    {
                        var dbItens = JT_Aplicacao.Classes.BaseRepository.GetAll<MItemComanda>();
                        if (dbItens != null)
                        {
                            foreach (var item in dbItens)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheItens[item.Id] = item;
                                }
                            }
                        }
                    }
                    catch (Exception exDb)
                    {
                        Console.WriteLine($"[FoodItemComandaService GetAll DB Fallback Error]: {exDb.Message}");
                    }
                }
            }
            else
            {
                try
                {
                    var dbItens = await base.GetAll();
                    if (dbItens != null)
                    {
                        foreach (var item in dbItens)
                        {
                            if (item.Id > 0)
                            {
                                resultado[item.Id] = item;
                                _cacheItens[item.Id] = item;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodItemComandaService GetAll Base Error]: {ex.Message}");
                }
            }

            return resultado.Values.OrderByDescending(i => i.Id).ToList();
        }

        public override async Task<MItemComanda?> GetById(int id)
        {
            if (_cacheItens.TryGetValue(id, out var emCache))
            {
                return emCache;
            }

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva($"{GetApiRoute()}/{id}");
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var item = await response.Content.ReadFromJsonAsync<MItemComanda>();
                        if (item != null)
                        {
                            _cacheItens[item.Id] = item;
                            return item;
                        }
                    }
                }
                catch { }

                if (!OperatingSystem.IsBrowser() && !string.IsNullOrWhiteSpace(JT_Aplicacao.Config.Config.Instancia?.Conexao?.StringConexao))
                {
                    try
                    {
                        var dbItem = JT_Aplicacao.Classes.BaseRepository.GetById<MItemComanda>(id);
                        if (dbItem != null)
                        {
                            _cacheItens[dbItem.Id] = dbItem;
                            return dbItem;
                        }
                    }
                    catch { }
                }
            }

            return await base.GetById(id);
        }

        public override async Task<int> SaveAsync(MItemComanda entity)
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
                            var created = await response.Content.ReadFromJsonAsync<MItemComanda>();
                            if (created != null && created.Id > 0)
                            {
                                entity.Id = created.Id;
                                _cacheItens[entity.Id] = entity;
                                return created.Id;
                            }
                            if (entity.Id > 0)
                            {
                                _cacheItens[entity.Id] = entity;
                                return entity.Id;
                            }
                        }
                        else
                        {
                            Console.WriteLine($"[FoodItemComandaService SaveAsync API Error] Status: {response.StatusCode}");
                        }
                    }
                    else
                    {
                        var url = ObterUrlEfetiva($"{GetApiRoute()}/{entity.Id}");
                        var response = await _client.PutAsJsonAsync(url, entity);
                        if (response.IsSuccessStatusCode)
                        {
                            _cacheItens[entity.Id] = entity;
                            return entity.Id;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodItemComandaService SaveAsync Exception]: {ex.Message}");
                }

                // Fallback para banco direto caso a API falhe (apenas quando não executando no WebAssembly do browser)
                if (!OperatingSystem.IsBrowser() && !string.IsNullOrWhiteSpace(JT_Aplicacao.Config.Config.Instancia?.Conexao?.StringConexao))
                {
                    try
                    {
                        int dbId;
                        if (isNew)
                        {
                            dbId = JT_Aplicacao.Classes.BaseRepository.Add(entity);
                            if (dbId > 0)
                            {
                                entity.Id = dbId;
                            }
                        }
                        else
                        {
                            bool ok = JT_Aplicacao.Classes.BaseRepository.Update(entity);
                            dbId = ok ? entity.Id : 0;
                        }

                        if (dbId > 0)
                        {
                            _cacheItens[entity.Id] = entity;
                            return dbId;
                        }
                    }
                    catch (Exception exDb)
                    {
                        Console.WriteLine($"[FoodItemComandaService SaveAsync DB Fallback Error]: {exDb.Message}");
                    }
                }

                return 0;
            }

            try
            {
                var baseId = await base.SaveAsync(entity);
                if (baseId > 0)
                {
                    if (entity.Id <= 0) entity.Id = baseId;
                    _cacheItens[entity.Id] = entity;
                }
                return baseId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FoodItemComandaService SaveAsync Base Error]: {ex.Message}");
                return 0;
            }
        }

        public override async Task<bool> Save(MItemComanda entity)
        {
            int res = await SaveAsync(entity);
            return res > 0;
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
                        _cacheItens.TryRemove(id, out _);
                        return true;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodItemComandaService Delete Exception]: {ex.Message}");
                    return false;
                }
            }

            var deleted = await base.Delete(id);
            if (deleted)
            {
                _cacheItens.TryRemove(id, out _);
            }
            return deleted;
        }
    }

    public class FoodAdicionaisItemComandaService : JT_Servicos.Restaurante.AdicionaisItemComandaService
    {
        private readonly HttpClient _client;
        private readonly ILogger<FoodAdicionaisItemComandaService>? _logger;
        private readonly ConcurrentDictionary<int, MAdicionaisItemComanda> _cacheAds = new();

        public FoodAdicionaisItemComandaService(
            HttpClient? httpClient = null,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<FoodAdicionaisItemComandaService>? logger = null) : base(httpClient)
        {
            _logger = logger;
            _client = FoodHttpClientHelper.ResolverHttpClient(httpClient, httpClientFactory);
            FoodHttpClientHelper.InjetarHttpClientNaBase(this, _client, _logger);
        }

        private string ObterUrlEfetiva(string relativePath) =>
            FoodHttpClientHelper.ObterUrlEfetiva(_client, relativePath);

        public override async Task<List<MAdicionaisItemComanda>> GetAll()
        {
            var resultado = new Dictionary<int, MAdicionaisItemComanda>();

            if (IsApiMode)
            {
                try
                {
                    var url = ObterUrlEfetiva(GetApiRoute());
                    var response = await _client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var apiAds = await response.Content.ReadFromJsonAsync<List<MAdicionaisItemComanda>>();
                        if (apiAds != null)
                        {
                            foreach (var item in apiAds)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheAds[item.Id] = item;
                                }
                            }
                        }
                    }
                }
                catch { }

                // Fallback para base.GetAll() se a API não retornou adicionais
                if (resultado.Count == 0)
                {
                    try
                    {
                        var baseAds = await base.GetAll();
                        if (baseAds != null)
                        {
                            foreach (var item in baseAds)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheAds[item.Id] = item;
                                }
                            }
                        }
                    }
                    catch { }
                }

                // Fallback para banco direto se a API não retornou itens ou falhou (apenas quando não executando no WebAssembly do browser)
                if (!OperatingSystem.IsBrowser() && resultado.Count == 0 && !string.IsNullOrWhiteSpace(JT_Aplicacao.Config.Config.Instancia?.Conexao?.StringConexao))
                {
                    try
                    {
                        var dbAds = JT_Aplicacao.Classes.BaseRepository.GetAll<MAdicionaisItemComanda>();
                        if (dbAds != null)
                        {
                            foreach (var item in dbAds)
                            {
                                if (item.Id > 0)
                                {
                                    resultado[item.Id] = item;
                                    _cacheAds[item.Id] = item;
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            else
            {
                try
                {
                    var dbAds = await base.GetAll();
                    if (dbAds != null)
                    {
                        foreach (var item in dbAds)
                        {
                            if (item.Id > 0)
                            {
                                resultado[item.Id] = item;
                                _cacheAds[item.Id] = item;
                            }
                        }
                    }
                }
                catch { }
            }

            return resultado.Values.OrderByDescending(i => i.Id).ToList();
        }

        public override async Task<int> SaveAsync(MAdicionaisItemComanda entity)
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
                            var created = await response.Content.ReadFromJsonAsync<MAdicionaisItemComanda>();
                            if (created != null && created.Id > 0)
                            {
                                entity.Id = created.Id;
                                _cacheAds[entity.Id] = entity;
                                return created.Id;
                            }
                            if (entity.Id > 0)
                            {
                                _cacheAds[entity.Id] = entity;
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
                            _cacheAds[entity.Id] = entity;
                            return entity.Id;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FoodAdicionaisItemComandaService SaveAsync Exception]: {ex.Message}");
                }

                // Fallback para banco direto caso a API falhe (apenas quando não executando no WebAssembly do browser)
                if (!OperatingSystem.IsBrowser() && !string.IsNullOrWhiteSpace(JT_Aplicacao.Config.Config.Instancia?.Conexao?.StringConexao))
                {
                    try
                    {
                        int dbId;
                        if (isNew)
                        {
                            dbId = JT_Aplicacao.Classes.BaseRepository.Add(entity);
                            if (dbId > 0)
                            {
                                entity.Id = dbId;
                            }
                        }
                        else
                        {
                            bool ok = JT_Aplicacao.Classes.BaseRepository.Update(entity);
                            dbId = ok ? entity.Id : 0;
                        }

                        if (dbId > 0)
                        {
                            _cacheAds[entity.Id] = entity;
                            return dbId;
                        }
                    }
                    catch (Exception exDb)
                    {
                        Console.WriteLine($"[FoodAdicionaisItemComandaService SaveAsync DB Fallback Error]: {exDb.Message}");
                    }
                }

                return 0;
            }

            try
            {
                var baseId = await base.SaveAsync(entity);
                if (baseId > 0)
                {
                    if (entity.Id <= 0) entity.Id = baseId;
                    _cacheAds[entity.Id] = entity;
                }
                return baseId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FoodAdicionaisItemComandaService SaveAsync Base Error]: {ex.Message}");
                return 0;
            }
        }
    }
}
