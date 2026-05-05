using FluentAssertions;
using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.Unit.Tests.Domain;

public class PessoaTests
{
    [Fact]
    public void Idade_DeveSerCalculadaCorretamente_ParaPessoaAdulta()
    {
        var pessoa = new Pessoa
        {
            Nome = "João Silva",
            DataNascimento = new DateTime(1990, 1, 1)
        };

        var idadeEsperada = DateTime.Today.Year - 1990;
        if (new DateTime(1990, 1, 1) > DateTime.Today.AddYears(-idadeEsperada))
            idadeEsperada--;

        pessoa.Idade.Should().Be(idadeEsperada);
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarTrue_ParaPessoaComExatamente18Anos()
    {
        var dataNascimento = DateTime.Today.AddYears(-18);
        var pessoa = new Pessoa { Nome = "Adulto Exato", DataNascimento = dataNascimento };

        pessoa.EhMaiorDeIdade().Should().BeTrue();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarTrue_ParaPessoaComMaisDe18Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "João Silva",
            DataNascimento = new DateTime(1990, 5, 10)
        };

        pessoa.EhMaiorDeIdade().Should().BeTrue();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaMenorDeIdade()
    {
        var dataNascimento = DateTime.Today.AddYears(-17).AddDays(1);
        var pessoa = new Pessoa { Nome = "Menor", DataNascimento = dataNascimento };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaPessoaComMenos18Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "Pedro Menor",
            DataNascimento = DateTime.Today.AddYears(-10)
        };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }

    [Fact]
    public void Idade_ComDataFutura_RetornaValorNegativo_DocumentandoBug004()
    {
        // BUG-004: domínio aceita data futura sem validar; API rejeita com 400, mas a entidade não
        var pessoaFutura = new Pessoa
        {
            Nome = "Futuro",
            DataNascimento = DateTime.Today.AddDays(1)
        };

        pessoaFutura.Idade.Should().BeLessThan(0);
    }

    [Fact]
    public void Idade_DeveConsiderar_AniversarioNaoOcorrido()
    {
        // Pessoa que ainda não fez aniversário esse ano
        var hojeAno = DateTime.Today.Year;
        var dataFuturaEsseAno = new DateTime(hojeAno, 12, 31);

        // Se a data de aniversário ainda não ocorreu esse ano
        if (dataFuturaEsseAno > DateTime.Today)
        {
            var pessoa = new Pessoa
            {
                Nome = "Quase Aniversário",
                DataNascimento = dataFuturaEsseAno.AddYears(-30)
            };

            // Deve ter 29 anos (ainda não completou 30 esse ano)
            pessoa.Idade.Should().Be(29);
        }
    }

    [Theory]
    [InlineData(0)]   // Recém-nascido
    [InlineData(5)]   // Criança
    [InlineData(17)]  // Adolescente
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaVariasIdadesAbaixoDe18(int anos)
    {
        var pessoa = new Pessoa
        {
            Nome = "Menor",
            DataNascimento = DateTime.Today.AddYears(-anos)
        };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }

    [Theory]
    [InlineData(18)]
    [InlineData(25)]
    [InlineData(65)]
    public void EhMaiorDeIdade_DeveRetornarTrue_ParaVariasIdadesAcimaDe18(int anos)
    {
        var pessoa = new Pessoa
        {
            Nome = "Adulto",
            DataNascimento = DateTime.Today.AddYears(-anos)
        };

        pessoa.EhMaiorDeIdade().Should().BeTrue();
    }

    [Fact]
    public void Id_DeveSerGeradoAutomaticamente()
    {
        var pessoa = new Pessoa { Nome = "Test", DataNascimento = DateTime.Today.AddYears(-20) };

        pessoa.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void IdsDistintos_ParaDiferentesInstancias()
    {
        var pessoa1 = new Pessoa { Nome = "P1", DataNascimento = DateTime.Today.AddYears(-20) };
        var pessoa2 = new Pessoa { Nome = "P2", DataNascimento = DateTime.Today.AddYears(-25) };

        pessoa1.Id.Should().NotBe(pessoa2.Id);
    }
}
