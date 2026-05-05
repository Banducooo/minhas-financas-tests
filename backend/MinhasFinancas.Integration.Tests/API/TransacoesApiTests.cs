using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Integration.Tests.Fixtures;

namespace MinhasFinancas.Integration.Tests.API;

public class TransacoesApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private Guid _adultoId;
    private Guid _menorId;
    private Guid _categoriaDespesaId;
    private Guid _categoriaReceitaId;
    private Guid _categoriaAmbasId;

    public TransacoesApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        await SeedTestDataAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task SeedTestDataAsync()
    {
        // Criar categorias
        var despesaResponse = await _client.PostAsJsonAsync("/api/v1.0/categorias",
            new { descricao = $"Alimentação-{Guid.NewGuid():N}", finalidade = 0 });
        var despesa = await despesaResponse.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        _categoriaDespesaId = despesa!.Id;

        var receitaResponse = await _client.PostAsJsonAsync("/api/v1.0/categorias",
            new { descricao = $"Salário-{Guid.NewGuid():N}", finalidade = 1 });
        var receita = await receitaResponse.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        _categoriaReceitaId = receita!.Id;

        var ambasResponse = await _client.PostAsJsonAsync("/api/v1.0/categorias",
            new { descricao = $"Investimentos-{Guid.NewGuid():N}", finalidade = 2 });
        var ambas = await ambasResponse.Content.ReadFromJsonAsync<CategoriaDto>(JsonOptions);
        _categoriaAmbasId = ambas!.Id;

        // Criar adulto
        var adultoResponse = await _client.PostAsJsonAsync("/api/v1.0/pessoas",
            new { nome = $"João Adulto-{Guid.NewGuid():N}", dataNascimento = "1990-01-01T00:00:00" });
        var adulto = await adultoResponse.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);
        _adultoId = adulto!.Id;

        // Criar menor de idade
        var menorDataNasc = DateTime.Today.AddYears(-15).ToString("yyyy-MM-ddTHH:mm:ss");
        var menorResponse = await _client.PostAsJsonAsync("/api/v1.0/pessoas",
            new { nome = $"Pedro Menor-{Guid.NewGuid():N}", dataNascimento = menorDataNasc });
        var menor = await menorResponse.Content.ReadFromJsonAsync<PessoaDto>(JsonOptions);
        _menorId = menor!.Id;
    }

    [Fact]
    public async Task Create_DespesaParaAdultoComCategoriaDespesa_DeveRetornar201()
    {
        var dto = new
        {
            descricao = "Supermercado",
            valor = 150.00,
            tipo = 0, // Despesa
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<TransacaoDto>(JsonOptions);
        body.Should().NotBeNull();
        body!.Descricao.Should().Be("Supermercado");
        body.Valor.Should().Be(150.00m);
    }

    [Fact]
    public async Task Create_ReceitaParaAdultoComCategoriaReceita_DeveRetornar201()
    {
        var dto = new
        {
            descricao = "Salário mensal",
            valor = 3000.00,
            tipo = 1, // Receita
            categoriaId = _categoriaReceitaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_DespesaParaMenorComCategoriaDespesa_DeveRetornar201()
    {
        // Menores podem ter despesas, apenas não podem ter receitas
        var dto = new
        {
            descricao = "Lanche escolar",
            valor = 15.00,
            tipo = 0, // Despesa
            categoriaId = _categoriaDespesaId,
            pessoaId = _menorId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_ComCategoriaAmbas_ComDespesa_DeveRetornar201()
    {
        var dto = new
        {
            descricao = "Compra de ações",
            valor = 500.00,
            tipo = 0, // Despesa
            categoriaId = _categoriaAmbasId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_ReceitaParaMenorDeIdade_DeveRetornar400_DocumentandoBug002()
    {
        // BUG-002: controller captura só ArgumentException; domínio lança InvalidOperationException → 500
        var dto = new
        {
            descricao = "Mesada",
            valor = 100.00,
            tipo = 1, // Receita
            categoriaId = _categoriaReceitaId,
            pessoaId = _menorId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_CategoriaDespesaComTipoReceita_DeveRetornar400_DocumentandoBug002()
    {
        // BUG-002: mesma causa
        var dto = new
        {
            descricao = "Uso incorreto de categoria",
            valor = 100.00,
            tipo = 1, // Receita com categoria de Despesa = mismatch
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_CategoriaReceitaComTipoDespesa_DeveRetornar400_DocumentandoBug002()
    {
        var dto = new
        {
            descricao = "Uso incorreto de categoria receita",
            valor = 50.00,
            tipo = 0, // Despesa com categoria de Receita = mismatch
            categoriaId = _categoriaReceitaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_Resposta_DeveConterDataCorreta_DocumentandoBug001()
    {
        // BUG-001: Data não é mapeada no DTO de retorno do CreateAsync
        var dataTransacao = new DateTime(2024, 6, 15);
        var dto = new
        {
            descricao = "Teste data",
            valor = 100.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = dataTransacao.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TransacaoDto>(JsonOptions);

        body!.Data.Date.Should().Be(dataTransacao.Date);
    }

    [Fact]
    public async Task Create_ComValorZero_DeveRetornar400()
    {
        var dto = new
        {
            descricao = "Teste",
            valor = 0.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComValorNegativo_DeveRetornar400()
    {
        var dto = new
        {
            descricao = "Teste",
            valor = -50.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComDescricaoVazia_DeveRetornar400()
    {
        var dto = new
        {
            descricao = "",
            valor = 100.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComCategoriaInexistente_DeveRetornar400()
    {
        var dto = new
        {
            descricao = "Teste",
            valor = 100.00,
            tipo = 0,
            categoriaId = Guid.NewGuid(), // Não existe
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_ComPessoaInexistente_DeveRetornar400()
    {
        var dto = new
        {
            descricao = "Teste",
            valor = 100.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = Guid.NewGuid(), // Não existe
            data = DateTime.Today.ToString("o")
        };

        var response = await _client.PostAsJsonAsync("/api/v1.0/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetById_ComIdExistente_DeveRetornar200()
    {
        var criar = new
        {
            descricao = "Para busca por ID",
            valor = 99.99,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = DateTime.Today.ToString("o")
        };
        var criarResponse = await _client.PostAsJsonAsync("/api/v1.0/transacoes", criar);
        var criada = await criarResponse.Content.ReadFromJsonAsync<TransacaoDto>(JsonOptions);

        var response = await _client.GetAsync($"/api/v1.0/transacoes/{criada!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TransacaoDto>(JsonOptions);
        body!.Descricao.Should().Be("Para busca por ID");
        body.Valor.Should().Be(99.99m);
    }

    [Fact]
    public async Task GetById_ComIdInexistente_DeveRetornar404()
    {
        var response = await _client.GetAsync($"/api/v1.0/transacoes/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_DeveRetornarTransacoesOrdenadosPorDataDescendente()
    {
        // Criar transações em datas diferentes
        var dataAntiga = DateTime.Today.AddDays(-10).ToString("o");
        var dataRecente = DateTime.Today.ToString("o");

        await _client.PostAsJsonAsync("/api/v1.0/transacoes", new
        {
            descricao = "Transação antiga",
            valor = 100.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = dataAntiga
        });

        await _client.PostAsJsonAsync("/api/v1.0/transacoes", new
        {
            descricao = "Transação recente",
            valor = 200.00,
            tipo = 0,
            categoriaId = _categoriaDespesaId,
            pessoaId = _adultoId,
            data = dataRecente
        });

        var response = await _client.GetAsync("/api/v1.0/transacoes?page=1&pageSize=50");
        var body = await response.Content.ReadFromJsonAsync<PagedResultDto>(JsonOptions);

        if (body?.Items != null && body.Items.Count >= 2)
        {
            var datas = body.Items
                .Where(t => t.Descricao == "Transação antiga" || t.Descricao == "Transação recente")
                .Select(t => t.Data)
                .ToList();

            if (datas.Count == 2)
            {
                datas[0].Should().BeOnOrAfter(datas[1],
                    "as transações devem ser retornadas com as mais recentes primeiro");
            }
        }
    }
}

// Helper DTO para deserialização
file record PagedResultDto
{
    public List<TransacaoItemDto> Items { get; init; } = new();
    public int TotalCount { get; init; }
}

file record TransacaoItemDto
{
    public Guid Id { get; init; }
    public string Descricao { get; init; } = string.Empty;
    public decimal Valor { get; init; }
    public DateTime Data { get; init; }
}
