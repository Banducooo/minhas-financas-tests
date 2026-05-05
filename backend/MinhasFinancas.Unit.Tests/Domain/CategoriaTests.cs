using FluentAssertions;
using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.Unit.Tests.Domain;

public class CategoriaTests
{
    [Fact]
    public void PermiteTipo_CategoriaDespesa_PermiteApenasTransacaoDespesa()
    {
        var categoria = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeTrue();
        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeFalse();
    }

    [Fact]
    public void PermiteTipo_CategoriaReceita_PermiteApenasTransacaoReceita()
    {
        var categoria = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };

        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeTrue();
        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeFalse();
    }

    [Fact]
    public void PermiteTipo_CategoriaAmbas_PermiteAmbosTipos()
    {
        var categoria = new Categoria
        {
            Descricao = "Investimentos",
            Finalidade = Categoria.EFinalidade.Ambas
        };

        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeTrue();
        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeTrue();
    }

    [Theory]
    [InlineData(Categoria.EFinalidade.Despesa, Transacao.ETipo.Despesa, true)]
    [InlineData(Categoria.EFinalidade.Despesa, Transacao.ETipo.Receita, false)]
    [InlineData(Categoria.EFinalidade.Receita, Transacao.ETipo.Receita, true)]
    [InlineData(Categoria.EFinalidade.Receita, Transacao.ETipo.Despesa, false)]
    [InlineData(Categoria.EFinalidade.Ambas, Transacao.ETipo.Despesa, true)]
    [InlineData(Categoria.EFinalidade.Ambas, Transacao.ETipo.Receita, true)]
    public void PermiteTipo_MatrizCompleta_DeFinalidadeVsTipo(
        Categoria.EFinalidade finalidade,
        Transacao.ETipo tipo,
        bool esperado)
    {
        var categoria = new Categoria { Descricao = "Teste", Finalidade = finalidade };

        categoria.PermiteTipo(tipo).Should().Be(esperado);
    }

    [Fact]
    public void Id_DeveSerGeradoAutomaticamente()
    {
        var categoria = new Categoria
        {
            Descricao = "Teste",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        categoria.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void IdsDistintos_ParaDiferentesInstancias()
    {
        var cat1 = new Categoria { Descricao = "C1", Finalidade = Categoria.EFinalidade.Despesa };
        var cat2 = new Categoria { Descricao = "C2", Finalidade = Categoria.EFinalidade.Receita };

        cat1.Id.Should().NotBe(cat2.Id);
    }

    [Fact]
    public void Transacoes_DeveIniciarVazia()
    {
        var categoria = new Categoria { Descricao = "Nova", Finalidade = Categoria.EFinalidade.Despesa };

        categoria.Transacoes.Should().BeEmpty();
    }
}
