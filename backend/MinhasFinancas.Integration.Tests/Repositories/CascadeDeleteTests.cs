using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Integration.Tests.Fixtures;

namespace MinhasFinancas.Integration.Tests.Repositories;

public class CascadeDeleteTests : IDisposable
{
    private readonly DatabaseFixture _fixture;

    public CascadeDeleteTests()
    {
        _fixture = new DatabaseFixture();
    }

    [Fact]
    public async Task DeletePessoa_ComTransacoes_DeveRemoverTransacoesEmCascata()
    {
        // Arrange
        var (adulto, _, despesa, receita, _) = await _fixture.SeedBasicDataAsync();

        var transacao1 = new Transacao
        {
            Descricao = "Compra supermercado",
            Valor = 150m,
            Tipo = Transacao.ETipo.Despesa,
            Data = DateTime.Today,
            Categoria = despesa,
            Pessoa = adulto
        };
        var transacao2 = new Transacao
        {
            Descricao = "Salário",
            Valor = 3000m,
            Tipo = Transacao.ETipo.Receita,
            Data = DateTime.Today,
            Categoria = receita,
            Pessoa = adulto
        };

        _fixture.DbContext.Transacoes.AddRange(transacao1, transacao2);
        await _fixture.DbContext.SaveChangesAsync();

        var idPessoa = adulto.Id;
        var idTransacao1 = transacao1.Id;
        var idTransacao2 = transacao2.Id;

        // Verify setup
        var transacoesAntes = await _fixture.DbContext.Transacoes
            .Where(t => t.PessoaId == idPessoa)
            .CountAsync();
        transacoesAntes.Should().Be(2);

        // Act - excluir a pessoa
        var pessoa = await _fixture.DbContext.Pessoas.FindAsync(idPessoa);
        _fixture.DbContext.Pessoas.Remove(pessoa!);
        await _fixture.DbContext.SaveChangesAsync();

        var pessoaAposDelete = await _fixture.DbContext.Pessoas.FindAsync(idPessoa);
        pessoaAposDelete.Should().BeNull();

        var transacoesApos = await _fixture.DbContext.Transacoes
            .Where(t => t.PessoaId == idPessoa)
            .CountAsync();
        transacoesApos.Should().Be(0);
    }

    [Fact]
    public async Task DeletePessoa_SemTransacoes_DeveExcluirSemErros()
    {
        // Arrange
        var (adulto, _, _, _, _) = await _fixture.SeedBasicDataAsync();
        var idPessoa = adulto.Id;

        // Act
        var pessoa = await _fixture.DbContext.Pessoas.FindAsync(idPessoa);
        _fixture.DbContext.Pessoas.Remove(pessoa!);

        var act = async () => await _fixture.DbContext.SaveChangesAsync();

        // Assert
        await act.Should().NotThrowAsync();
        var pessoaApos = await _fixture.DbContext.Pessoas.FindAsync(idPessoa);
        pessoaApos.Should().BeNull();
    }

    [Fact]
    public async Task DeleteCategoria_ComTransacoes_DeveLancarExcecaoDeConstraintFK()
    {
        // Categoria não tem cascata configurada, deve violar FK constraint
        var (adulto, _, despesa, _, _) = await _fixture.SeedBasicDataAsync();

        var transacao = new Transacao
        {
            Descricao = "Gasto",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa,
            Data = DateTime.Today,
            Categoria = despesa,
            Pessoa = adulto
        };
        _fixture.DbContext.Transacoes.Add(transacao);
        await _fixture.DbContext.SaveChangesAsync();

        var cat = await _fixture.DbContext.Categorias.FindAsync(despesa.Id);
        _fixture.DbContext.Categorias.Remove(cat!);

        var act = async () => await _fixture.DbContext.SaveChangesAsync();

        await act.Should().ThrowAsync<Exception>(
            "excluir categoria com transações deve violar FK constraint — sem cascata configurada");
    }

    [Fact]
    public async Task TransacoesDeOutraPessoa_NaoDevemSerAfetadas_AoExcluirPessoa()
    {
        // Arrange
        var (adulto, menor, despesa, _, _) = await _fixture.SeedBasicDataAsync();

        var transacaoAdulto = new Transacao
        {
            Descricao = "Gasto do adulto",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa,
            Data = DateTime.Today,
            Categoria = despesa,
            Pessoa = adulto
        };
        var transacaoMenor = new Transacao
        {
            Descricao = "Gasto do menor",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa,
            Data = DateTime.Today,
            Categoria = despesa,
            Pessoa = menor
        };

        _fixture.DbContext.Transacoes.AddRange(transacaoAdulto, transacaoMenor);
        await _fixture.DbContext.SaveChangesAsync();

        var idMenor = menor.Id;
        var idTransacaoMenor = transacaoMenor.Id;

        // Act - excluir adulto
        var pessoaAdulto = await _fixture.DbContext.Pessoas.FindAsync(adulto.Id);
        _fixture.DbContext.Pessoas.Remove(pessoaAdulto!);
        await _fixture.DbContext.SaveChangesAsync();

        var transacaoMenorApos = await _fixture.DbContext.Transacoes.FindAsync(idTransacaoMenor);
        transacaoMenorApos.Should().NotBeNull();
        transacaoMenorApos!.PessoaId.Should().Be(idMenor);
    }

    public void Dispose()
    {
        _fixture.Dispose();
    }
}
