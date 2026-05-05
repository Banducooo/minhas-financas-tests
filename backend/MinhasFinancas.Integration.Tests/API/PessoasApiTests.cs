using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.ValueObjects;
using MinhasFinancas.Integration.Tests.Fixtures;

namespace MinhasFinancas.Integration.Tests.API;

public class PessoasApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public PessoasApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetAll_DeveRetornar200_ComListaVaziaOuPopulada()
    {
        var response = await _client.GetAsync("/api/v1.0/pessoas");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Create_ComDadosValidos_DeveRetornar201()
    {
        var dto = new
        {
            nome = "Ana Souza",
            dataNascimento = "1992-08-20T00:00:00"
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);
        body.Should().NotBeNull();
        body!.Nome.Should().Be("Ana Souza");
        body.Id.Should().NotBeEmpty();
        body.Idade.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Create_ComNomeVazio_DeveRetornar400()
    {
        var dto = new { nome = "", dataNascimento = "1990-01-01T00:00:00" };

        var response = await _client.PostAsJsonAsync("/api/v1.0/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComDataNascimentoFutura_DeveRetornar400()
    {
        var dto = new
        {
            nome = "Futuro",
            dataNascimento = DateTime.Today.AddYears(1).ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_ComIdExistente_DeveRetornar200()
    {
        // Criar pessoa primeiro
        var criar = new { nome = "Carlos Silva", dataNascimento = "1988-03-15T00:00:00" };
        var criarResponse = await _client.PostAsJsonAsync("/api/v1.0/pessoas", criar);
        criarResponse.EnsureSuccessStatusCode();
        var criada = await criarResponse.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);

        var response = await _client.GetAsync($"/api/v1.0/pessoas/{criada!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);
        body!.Id.Should().Be(criada.Id);
        body.Nome.Should().Be("Carlos Silva");
    }

    [Fact]
    public async Task GetById_ComIdInexistente_DeveRetornar404()
    {
        var response = await _client.GetAsync($"/api/v1.0/pessoas/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_ComDadosValidos_DeveRetornar204()
    {
        var criar = new { nome = "Nome Original", dataNascimento = "1985-07-20T00:00:00" };
        var criarResponse = await _client.PostAsJsonAsync("/api/v1.0/pessoas", criar);
        var criada = await criarResponse.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);

        var atualizar = new { nome = "Nome Atualizado", dataNascimento = "1985-07-20T00:00:00" };
        var response = await _client.PutAsJsonAsync($"/api/v1.0/pessoas/{criada!.Id}", atualizar);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Update_ComIdInexistente_DeveRetornar404()
    {
        var dto = new { nome = "Qualquer", dataNascimento = "1990-01-01T00:00:00" };

        var response = await _client.PutAsJsonAsync($"/api/v1.0/pessoas/{Guid.NewGuid()}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ComIdExistente_DeveRetornar204()
    {
        var criar = new { nome = "Para Deletar", dataNascimento = "1995-12-01T00:00:00" };
        var criarResponse = await _client.PostAsJsonAsync("/api/v1.0/pessoas", criar);
        var criada = await criarResponse.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);

        var response = await _client.DeleteAsync($"/api/v1.0/pessoas/{criada!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_ComIdInexistente_DeveRetornar404_DocumentandoBug003()
    {
        // BUG-003: serviço não lança KeyNotFoundException → repositório ignora ID inexistente → retorna 204
        var response = await _client.DeleteAsync($"/api/v1.0/pessoas/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_ComBusca_DeveRetornarSomenteResultadosFiltrados()
    {
        // Criar pessoas com nomes distintos
        await _client.PostAsJsonAsync("/api/v1.0/pessoas", new { nome = "Pessoa Busca Alpha", dataNascimento = "1990-01-01T00:00:00" });
        await _client.PostAsJsonAsync("/api/v1.0/pessoas", new { nome = "Pessoa Beta Diferente", dataNascimento = "1990-01-01T00:00:00" });

        var response = await _client.GetAsync("/api/v1.0/pessoas?search=Alpha");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<PessoaDto>>(JsonOptions);
        body.Should().NotBeNull();
        body!.Items.Should().OnlyContain(p => p.Nome.Contains("Alpha", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Create_PessoaAdulta_DeveCalcularIdadeCorretamente()
    {
        var anoNascimento = DateTime.Today.Year - 30;
        var dto = new { nome = "Adulto Teste", dataNascimento = $"{anoNascimento}-01-01T00:00:00" };

        var response = await _client.PostAsJsonAsync("/api/v1.0/pessoas", dto);
        var body = await response.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);

        body!.Idade.Should().BeGreaterThanOrEqualTo(29).And.BeLessThanOrEqualTo(31);
    }
}
