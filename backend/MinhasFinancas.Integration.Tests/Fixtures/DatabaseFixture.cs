using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Infrastructure;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Integration.Tests.Fixtures;

/// <summary>
/// Fixture que fornece um DbContext com SQLite em memória para testes de integração.
/// A conexão é mantida aberta durante todo o ciclo de vida do fixture para que o banco
/// em memória não seja descartado entre operações.
/// </summary>
public class DatabaseFixture : IDisposable
{
    private readonly SqliteConnection _connection;
    public MinhasFinancasDbContext DbContext { get; private set; }
    public UnitOfWork UnitOfWork { get; private set; }

    public DatabaseFixture()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MinhasFinancasDbContext>()
            .UseSqlite(_connection)
            .Options;

        DbContext = new MinhasFinancasDbContext(options);
        DbContext.Database.EnsureCreated();

        UnitOfWork = new UnitOfWork(DbContext);
    }

    public void ResetDatabase()
    {
        DbContext.Transacoes.RemoveRange(DbContext.Transacoes);
        DbContext.Pessoas.RemoveRange(DbContext.Pessoas);
        DbContext.Categorias.RemoveRange(DbContext.Categorias);
        DbContext.SaveChanges();
    }

    public async Task<(Pessoa adulto, Pessoa menor, Categoria despesa, Categoria receita, Categoria ambas)>
        SeedBasicDataAsync()
    {
        var adulto = new Pessoa
        {
            Nome = "João Adulto",
            DataNascimento = new DateTime(1990, 1, 1)
        };
        var menor = new Pessoa
        {
            Nome = "Pedro Menor",
            DataNascimento = DateTime.Today.AddYears(-15)
        };
        var despesa = new Categoria { Descricao = "Alimentação", Finalidade = Categoria.EFinalidade.Despesa };
        var receita = new Categoria { Descricao = "Salário", Finalidade = Categoria.EFinalidade.Receita };
        var ambas = new Categoria { Descricao = "Investimentos", Finalidade = Categoria.EFinalidade.Ambas };

        DbContext.Pessoas.AddRange(adulto, menor);
        DbContext.Categorias.AddRange(despesa, receita, ambas);
        await DbContext.SaveChangesAsync();

        return (adulto, menor, despesa, receita, ambas);
    }

    public void Dispose()
    {
        DbContext.Dispose();
        _connection.Dispose();
    }
}
