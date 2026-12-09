using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JT_Classes.Restaurante;
using JT_Food.Shared.BusinessLogic;
using JT_Food.Shared.Domain.Entities;
using JT_Food.Shared.Domain.Enums;
using JT_Food.Shared.Services.Implementations;
using JT_Food.Shared.Services.Interfaces;
using JT_Servicos.Restaurante;
using Xunit;
using DomainMesa = JT_Classes.Restaurante.Mesa;
using DomainComanda = JT_Classes.Restaurante.Comanda;

namespace JT_Food.Tests
{
    public class OperacionalLogicTests
    {
        private sealed class FakeCaixaService : CaixaService
        {
            public List<MCaixa> Items { get; } = new();
            public override Task<List<MCaixa>> GetAll() => Task.FromResult(new List<MCaixa>(Items));
            public override Task<MCaixa?> GetById(int id) => Task.FromResult(Items.FirstOrDefault(c => c.Id == id));
            public override Task<int> SaveAsync(MCaixa entity)
            {
                if (entity.Id == 0)
                {
                    entity.Id = Items.Any() ? Items.Max(c => c.Id) + 1 : 1;
                    Items.Add(entity);
                }
                else
                {
                    var idx = Items.FindIndex(c => c.Id == entity.Id);
                    if (idx >= 0) Items[idx] = entity;
                    else Items.Add(entity);
                }
                return Task.FromResult(entity.Id);
            }
        }

        private sealed class FakeMovimentacaoCaixaService : MovimentacaoCaixaService
        {
            public List<MMovimentacaoCaixa> Items { get; } = new();
            public bool ForceFailSave { get; set; }

            public override Task<List<MMovimentacaoCaixa>> GetAll() => Task.FromResult(new List<MMovimentacaoCaixa>(Items));
            public override Task<int> SaveAsync(MMovimentacaoCaixa entity)
            {
                if (ForceFailSave) return Task.FromResult(0);
                entity.Id = Items.Any() ? Items.Max(m => m.Id) + 1 : 1;
                Items.Add(entity);
                return Task.FromResult(entity.Id);
            }
        }

        private sealed class FakePagamentoComandaService : PagamentoComandaService
        {
            public List<MPagamentoComanda> Items { get; } = new();
            public override Task<List<MPagamentoComanda>> GetAll() => Task.FromResult(new List<MPagamentoComanda>(Items));
            public override Task<int> SaveAsync(MPagamentoComanda entity)
            {
                entity.Id = Items.Any() ? Items.Max(p => p.Id) + 1 : 1;
                Items.Add(entity);
                return Task.FromResult(entity.Id);
            }
            public override Task<bool> Delete(int id)
            {
                var removed = Items.RemoveAll(p => p.Id == id) > 0;
                return Task.FromResult(removed);
            }
        }

        private sealed class FakeComandaService : ComandaService
        {
            public List<DomainComanda> Items { get; } = new();
            public override Task<List<DomainComanda>> GetAll() => Task.FromResult(new List<DomainComanda>(Items));
            public override Task<DomainComanda?> GetById(int id) => Task.FromResult(Items.FirstOrDefault(c => c.Id == id));
            public override Task<int> SaveAsync(DomainComanda entity)
            {
                if (entity.Id == 0)
                {
                    entity.Id = Items.Any() ? Items.Max(c => c.Id) + 1 : 1;
                    Items.Add(entity);
                }
                else
                {
                    var idx = Items.FindIndex(c => c.Id == entity.Id);
                    if (idx >= 0) Items[idx] = entity;
                    else Items.Add(entity);
                }
                return Task.FromResult(entity.Id);
            }
        }

        private sealed class FakeMesaService : MesaService
        {
            public List<DomainMesa> Items { get; } = new();
            public override Task<List<DomainMesa>> GetAll() => Task.FromResult(new List<DomainMesa>(Items));
            public override Task<int> SaveAsync(DomainMesa entity)
            {
                if (entity.Id == 0)
                {
                    entity.Id = Items.Any() ? Items.Max(m => m.Id) + 1 : 1;
                    Items.Add(entity);
                }
                else
                {
                    var idx = Items.FindIndex(m => m.Id == entity.Id);
                    if (idx >= 0) Items[idx] = entity;
                    else Items.Add(entity);
                }
                return Task.FromResult(entity.Id);
            }
        }

        private sealed class FakeItemComandaService : ItemComandaService
        {
            public List<MItemComanda> Items { get; } = new();
            public override Task<List<MItemComanda>> GetAll() => Task.FromResult(new List<MItemComanda>(Items));
            public override Task<MItemComanda?> GetById(int id) => Task.FromResult(Items.FirstOrDefault(i => i.Id == id));
            public override Task<int> SaveAsync(MItemComanda entity)
            {
                if (entity.Id == 0)
                {
                    entity.Id = Items.Any() ? Items.Max(i => i.Id) + 1 : 1;
                    Items.Add(entity);
                }
                else
                {
                    var idx = Items.FindIndex(i => i.Id == entity.Id);
                    if (idx >= 0) Items[idx] = entity;
                    else Items.Add(entity);
                }
                return Task.FromResult(entity.Id);
            }
        }

        private sealed class FakeProdutoService : ProdutoRestauranteService
        {
            public List<MProduto> Items { get; } = new();
            public override Task<MProduto?> GetById(int id) => Task.FromResult(Items.FirstOrDefault(p => p.Id == id));
        }

        private sealed class FakeReceitaService : ReceitaService
        {
            public override Task<List<MReceita>> GetAll() => Task.FromResult(new List<MReceita>());
        }

        private sealed class FakeLoteInsumoService : LoteInsumoService
        {
            public override Task<List<MLoteInsumo>> GetAll() => Task.FromResult(new List<MLoteInsumo>());
        }

        private sealed class FakeProducaoService : ProducaoService
        {
            public override Task<int> SaveAsync(MProducao entity) => Task.FromResult(1);
        }

        private sealed class FakeMemoriaCalculoService : MemoriaCalculoService
        {
            public override Task<int> SaveAsync(MMemoriaCalculo entity) => Task.FromResult(1);
        }

        private sealed class FakeAdicionaisService : AdicionaisItemComandaService
        {
            public override Task<List<MAdicionaisItemComanda>> GetAll() => Task.FromResult(new List<MAdicionaisItemComanda>());
        }

        private static (CaixaLogic Logic, FakeCaixaService Caixa, FakeMovimentacaoCaixaService Mov, FakePagamentoComandaService Pag, FakeComandaService Cmd, FakeMesaService Mesa) CriarCaixaSuite()
        {
            var caixa = new FakeCaixaService();
            var mov = new FakeMovimentacaoCaixaService();
            var pag = new FakePagamentoComandaService();
            var cmd = new FakeComandaService();
            var mesa = new FakeMesaService();
            var layout = new MesaLayoutService(mesa, cmd);
            var logic = new CaixaLogic(caixa, mov, pag, cmd, mesa, layout);
            return (logic, caixa, mov, pag, cmd, mesa);
        }

        [Fact]
        public async Task CaixaLogic_AbrirCaixa_RejeitaSaldoNegativo_EImpedeDoisCaixasAbertos()
        {
            var (logic, _, mov, _, _, _) = CriarCaixaSuite();

            var negativo = await logic.AbrirCaixaAsync("1", -10, "Teste");
            Assert.False(negativo.Sucesso);

            var abertura = await logic.AbrirCaixaAsync("1", 150.50, "Turno Manhã");
            Assert.True(abertura.Sucesso);
            Assert.Single(mov.Items);
            Assert.Equal(150.50, mov.Items[0].Valor);

            var duplicado = await logic.AbrirCaixaAsync("2", 100, "Segundo caixa");
            Assert.False(duplicado.Sucesso);
        }

        [Fact]
        public async Task CaixaLogic_RegistrarPagamentoParcial_RevertePagamentoSeMovimentacaoFalhar()
        {
            var (logic, _, mov, pag, _, _) = CriarCaixaSuite();
            await logic.AbrirCaixaAsync("1", 100, null);

            mov.ForceFailSave = true;
            var res = await logic.RegistrarPagamentoParcialAsync("10", "Pix", 50.00, "1");

            Assert.False(res.Sucesso);
            Assert.Empty(pag.Items);
        }

        [Fact]
        public async Task CaixaLogic_FinalizarComanda_BloqueiaComSaldoPendente_ELiberaMesaQuandoQuitada()
        {
            var (logic, _, _, _, cmd, mesa) = CriarCaixaSuite();
            await logic.AbrirCaixaAsync("1", 100, null);

            mesa.Items.Add(new DomainMesa { Id = 1, Identificacao = "Mesa 01", Capacidade = 4, Status = StatusMesaConsts.Ocupada });
            cmd.Items.Add(new DomainComanda { Id = 10, MesaId = "Mesa 01", Status = "Aberta", Total = 80.00 });

            var pendente = await logic.FinalizarComandaConsolidadaELiberarMesaAsync(10);
            Assert.False(pendente.Sucesso);

            var pgto = await logic.RegistrarPagamentoParcialAsync("10", "Cartão Crédito", 80.00, "1");
            Assert.True(pgto.Sucesso);

            var quitada = await logic.FinalizarComandaConsolidadaELiberarMesaAsync(10);
            Assert.True(quitada.Sucesso);
            Assert.Equal("Fechada", cmd.Items[0].Status);
            Assert.Equal(StatusMesaConsts.Livre, mesa.Items[0].Status);
        }

        [Fact]
        public void CaixaLogic_CalcularDivisaoConta_CalculaCouvertServicoEDesconto()
        {
            var (logic, _, _, _, _, _) = CriarCaixaSuite();

            var (porPessoa, couvertTotal, servicoTotal) = logic.CalcularDivisaoConta(
                subtotalItens: 100.00,
                quantidadePessoas: 2,
                cobrarCouvert: true,
                valorCouvertUnitario: 10.00,
                cobrarServico: true,
                percentualServico: 10.0,
                desconto: 10.00);

            // 100 + 20 (couvert) + 10 (serviço) - 10 (desconto) = 120 / 2 = 60
            Assert.Equal(20.00, couvertTotal);
            Assert.Equal(10.00, servicoTotal);
            Assert.Equal(60.00, porPessoa);
        }

        [Fact]
        public async Task KDSLogic_AvancaCicloCompleto_EBloqueiaCancelado()
        {
            var itemSvc = new FakeItemComandaService();
            var prodSvc = new FakeProdutoService();
            prodSvc.Items.Add(new MProduto { Id = 5, Nome = "Smash Burger", PossuiReceita = false, Preco = 30m });

            itemSvc.Items.Add(new MItemComanda { Id = 1, ComandaId = "10", ProdutoId = "5", NomeProduto = "Smash Burger", Quantidade = 1, Status = "Confirmado" });
            itemSvc.Items.Add(new MItemComanda { Id = 2, ComandaId = "10", ProdutoId = "5", NomeProduto = "Chopp Pilsen", Quantidade = 1, Status = "Cancelado" });

            var producaoLogic = new ProducaoLogic(
                prodSvc,
                new FakeReceitaService(),
                new FakeLoteInsumoService(),
                new FakeProducaoService(),
                new FakeMemoriaCalculoService(),
                new FakeAdicionaisService());

            var kds = new KDSLogic(itemSvc, producaoLogic);

            Assert.Equal("Bar", KDSLogic.IdentificarSetorItem("Chopp Pilsen"));
            Assert.Equal("Chapa", KDSLogic.IdentificarSetorItem("Smash Burger"));
            Assert.Equal("Cozinha", KDSLogic.IdentificarSetorItem("Risoto de Funghi"));

            var s1 = await kds.AvancarStatusItemAsync(1);
            Assert.True(s1.Sucesso);
            Assert.Equal("Em Produção", s1.NovoStatus);

            var s2 = await kds.AvancarStatusItemAsync(1);
            Assert.True(s2.Sucesso);
            Assert.Equal("Saída para Entrega", s2.NovoStatus);

            var s3 = await kds.AvancarStatusItemAsync(1);
            Assert.True(s3.Sucesso);
            Assert.Equal("Entregue", s3.NovoStatus);

            var cancelado = await kds.AvancarStatusItemAsync(2);
            Assert.False(cancelado.Sucesso);
        }

        [Fact]
        public async Task ComandaOperacionalService_ImpedeAberturaComCaixaFechado_ENaoDuplicaPorMesaOuCartao()
        {
            var (caixaLogic, _, _, _, cmdSvc, mesaSvc) = CriarCaixaSuite();
            var itemSvc = new FakeItemComandaService();
            var layout = new MesaLayoutService(mesaSvc, cmdSvc);
            var opSvc = new ComandaOperacionalService(cmdSvc, mesaSvc, itemSvc, layout, caixaLogic);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                opSvc.AbrirComandaFlexivelAsync("101", "João", "Mesa 01"));

            await caixaLogic.AbrirCaixaAsync("1", 50, null);

            var c1 = await opSvc.AbrirComandaFlexivelAsync("101", "João", "Mesa 01");
            var c2 = await opSvc.AbrirComandaFlexivelAsync("101", "João", "Mesa 02");

            Assert.Equal(c1.Id, c2.Id);
            Assert.Equal("Mesa 02", c2.MesaId);

            itemSvc.Items.Add(new MItemComanda { Id = 1, ComandaId = c1.Id.ToString(), Quantidade = 2, PrecoUnitario = 25, TotalItem = 50, Status = "Pendente" });
            itemSvc.Items.Add(new MItemComanda { Id = 2, ComandaId = c1.Id.ToString(), Quantidade = 1, PrecoUnitario = 15, TotalItem = 15, Status = "Cancelado" });

            var total = await opSvc.RecalcularTotalComandaAsync(c1.Id);
            Assert.Equal(50.00, total);
        }
    }
}
