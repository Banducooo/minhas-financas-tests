using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.ValueObjects;
using MinhasFinancas.Integration.Tests.Fixtures;

namespace MinhasFinancas.Integration.Tests.API;

public class CategoriasApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public CategoriasApiTests(ApiFactory factory)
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
    public async Task GetAll_DeveRetornar200()
    {
        var response = await _client.GetAsync("/api/v1.0/categorias");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Create_ComFinalidadeDespesa_DeveRetornar201()
    {
        var dto = new { descricao = "Alimentação", finalidade = 0 };

        var response = await _client.PostAsJsonAsync("/api/v1.0/categorias", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        body.Should().NotBeNull();
        body!.Descricao.Should().Be("Alimentação");
        body.Finalidade.Should().Be(Categoria.EFinalidade.Despesa);
        body.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Create_ComFinalidadeReceita_DeveRetornar201()
    {
        var dto = new { descricao = "Salário", finalidade = 1 };

        var response = await _client.PostAsJsonAsync("/api/v1.0/categorias", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        body!.Finalidade.Should().Be(Categoria.EFinalidade.Receita);
    }

    [Fact]
    public async Task Create_ComFinalidadeAmbas_DeveRetornar201()
    {
        var dto = new { descricao = "Investimentos", finalidade = 2 };

        var response = await _client.PostAsJsonAsync("/api/v1.0/categorias", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        body!.Finalidade.Should().Be(Categoria.EFinalidade.Ambas);
    }

    [Fact]
    public async Task Create_ComDescricaoVazia_DeveRetornar400()
    {
        var dto = new { descricao = "", finalidade = 0 };

        var response = await _client.PostAsJsonAsync("/api/v1.0/categorias", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComDescricaoMuitoLonga_DeveRetornar400()
    {
        var dto = new { descricao = new string('X', 201), finalidade = 0 };

        var response = await _client.PostAsJsonAsync("/api/v1.0/categorias", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_ComIdExistente_DeveRetornar200()
    {
        var criar = new { descricao = "Transporte", finalidade = 0 };
        var criarResponse = await _client.PostAsJsonAsync("/api/v1.0/categorias", criar);
        var criada = await criarResponse.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);

        var response = await _client.GetAsync($"/api/v1.0/categorias/{criada!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        body!.Descricao.Should().Be("Transporte");
    }

    [Fact]
    public async Task GetById_ComIdInexistente_DeveRetornar404()
    {
        var response = await _client.GetAsync($"/api/v1.0/categorias/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_ComPaginacao_DeveRespeitarPageSize()
    {
        for (int i = 1; i <= 5; i++)
        {
            await _client.PostAsJsonAsync("/api/v1.0/categorias",
                new { descricao = $"Categoria Paginacao {i}", finalidade = 0 });
        }

        var response = await _client.GetAsync("/api/v1.0/categorias?page=1&pageSize=3");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<PagedResult<CategoriaDto>>(JsonOptions);
        body.Should().NotBeNull();
        body!.Items.Count().Should().BeLessOrEqualTo(3);
        body.PageSize.Should().Be(3);
    }
}
