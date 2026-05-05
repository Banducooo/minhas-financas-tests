using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using System.ComponentModel.DataAnnotations;

namespace MinhasFinancas.Unit.Tests.DTOs;

public class PessoaValidationTests
{
    [Fact]
    public void ValidarDataNascimento_DataPassada_DeveRetornarSucesso()
    {
        var dataPassada = DateTime.Today.AddYears(-20);
        var resultado = PessoaValidation.ValidarDataNascimento(dataPassada, null!);

        resultado.Should().Be(ValidationResult.Success);
    }

    [Fact]
    public void ValidarDataNascimento_DataHoje_DeveRetornarSucesso()
    {
        var resultado = PessoaValidation.ValidarDataNascimento(DateTime.Today, null!);

        resultado.Should().Be(ValidationResult.Success);
    }

    [Fact]
    public void ValidarDataNascimento_DataFutura_DeveRetornarErro()
    {
        var dataFutura = DateTime.Today.AddDays(1);
        var resultado = PessoaValidation.ValidarDataNascimento(dataFutura, null!);

        resultado.Should().NotBeNull();
        resultado!.ErrorMessage.Should().Contain("futuro");
    }

    [Fact]
    public void ValidarDataNascimento_DataMuitoFutura_DeveRetornarErro()
    {
        var dataFutura = DateTime.Today.AddYears(10);
        var resultado = PessoaValidation.ValidarDataNascimento(dataFutura, null!);

        resultado.Should().NotBeNull();
        resultado!.ErrorMessage.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void CreatePessoaDto_ComNomeVazio_FalhaValidacao()
    {
        var dto = new CreatePessoaDto
        {
            Nome = "",
            DataNascimento = DateTime.Today.AddYears(-20)
        };

        var resultados = new List<ValidationResult>();
        var contexto = new ValidationContext(dto);
        var valido = Validator.TryValidateObject(dto, contexto, resultados, validateAllProperties: true);

        valido.Should().BeFalse();
        resultados.Should().Contain(r => r.ErrorMessage!.Contains("Nome"));
    }

    [Fact]
    public void CreatePessoaDto_ComNomeMuitoLongo_FalhaValidacao()
    {
        var dto = new CreatePessoaDto
        {
            Nome = new string('A', 201),
            DataNascimento = DateTime.Today.AddYears(-20)
        };

        var resultados = new List<ValidationResult>();
        var contexto = new ValidationContext(dto);
        var valido = Validator.TryValidateObject(dto, contexto, resultados, validateAllProperties: true);

        valido.Should().BeFalse();
        resultados.Should().Contain(r => r.ErrorMessage!.Contains("200"));
    }

    [Fact]
    public void CreatePessoaDto_ComNomeDe200Chars_PassaValidacao()
    {
        var dto = new CreatePessoaDto
        {
            Nome = new string('A', 200),
            DataNascimento = DateTime.Today.AddYears(-20)
        };

        var resultados = new List<ValidationResult>();
        var contexto = new ValidationContext(dto);
        var valido = Validator.TryValidateObject(dto, contexto, resultados, validateAllProperties: true);

        valido.Should().BeTrue();
        resultados.Should().BeEmpty();
    }
}
