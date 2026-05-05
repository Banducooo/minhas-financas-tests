using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Domain.ValueObjects;
using Moq;

namespace MinhasFinancas.Unit.Tests.Application;

public class TransacaoServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUoW;
    private readonly Mock<ICategoriaRepository> _mockCatRepo;
    private readonly Mock<IPessoaRepository> _mockPessoaRepo;
    private readonly Mock<ITransacaoRepository> _mockTransacaoRepo;
    private readonly TransacaoService _service;

    public TransacaoServiceTests()
    {
        _mockUoW = new Mock<IUnitOfWork>();
        _mockCatRepo = new Mock<ICategoriaRepository>();
        _mockPessoaRepo = new Mock<IPessoaRepository>();
        _mockTransacaoRepo = new Mock<ITransacaoRepository>();

        _mockUoW.Setup(u => u.Categorias).Returns(_mockCatRepo.Object);
        _mockUoW.Setup(u => u.Pessoas).Returns(_mockPessoaRepo.Object);
        _mockUoW.Setup(u => u.Transacoes).Returns(_mockTransacaoRepo.Object);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        _service = new TransacaoService(_mockUoW.Object);
    }

    [Fact]
    public async Task CreateAsync_MenorDeIdade_ComReceita_DeveLancarInvalidOperationException()
    {
        var categoriaReceita = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };
        var menorDeIdade = new Pessoa
        {
            Nome = "Pedro Menor",
            DataNascimento = DateTime.Today.AddYears(-15)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaReceita);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(menorDeIdade);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Renda",
            Valor = 500m,
            Tipo = Transacao.ETipo.Receita,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Menores de 18 anos não podem registrar receitas*");
    }

    [Fact]
    public async Task CreateAsync_MenorDeIdade_ComDespesa_DevePermitir()
    {
        var categoriaDespesa = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };
        var menorDeIdade = new Pessoa
        {
            Nome = "Pedro Menor",
            DataNascimento = DateTime.Today.AddYears(-15)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaDespesa);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(menorDeIdade);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Lanche",
            Valor = 20m,
            Tipo = Transacao.ETipo.Despesa,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateAsync_MaiorDeIdadeComExatos18Anos_ComReceita_DevePermitir()
    {
        var categoriaReceita = new Categoria
        {
            Descricao = "Freelance",
            Finalidade = Categoria.EFinalidade.Receita
        };
        var pessoaCom18Anos = new Pessoa
        {
            Nome = "Jovem Adulto",
            DataNascimento = DateTime.Today.AddYears(-18)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaReceita);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(pessoaCom18Anos);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Trabalho",
            Valor = 1000m,
            Tipo = Transacao.ETipo.Receita,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateAsync_CategoriaDespesa_ComTransacaoReceita_DeveLancarInvalidOperationException()
    {
        var categoriaDespesa = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };
        var adulto = new Pessoa
        {
            Nome = "João Adulto",
            DataNascimento = new DateTime(1990, 1, 1)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaDespesa);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Salário",
            Valor = 3000m,
            Tipo = Transacao.ETipo.Receita, // MISMATCH: using Receita with Despesa category
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*categoria de despesa*");
    }

    [Fact]
    public async Task CreateAsync_CategoriaReceita_ComTransacaoDespesa_DeveLancarInvalidOperationException()
    {
        var categoriaReceita = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };
        var adulto = new Pessoa
        {
            Nome = "Maria Adulta",
            DataNascimento = new DateTime(1985, 6, 15)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaReceita);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Compra",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa, // MISMATCH: using Despesa with Receita category
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*categoria de receita*");
    }

    [Fact]
    public async Task CreateAsync_CategoriaAmbas_ComDespesa_DevePermitir()
    {
        var categoriaAmbas = new Categoria
        {
            Descricao = "Investimentos",
            Finalidade = Categoria.EFinalidade.Ambas
        };
        var adulto = new Pessoa { Nome = "João", DataNascimento = new DateTime(1990, 1, 1) };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaAmbas);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Compra de ações",
            Valor = 500m,
            Tipo = Transacao.ETipo.Despesa,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        await _service.CreateAsync(dto);

        _mockTransacaoRepo.Verify(r => r.AddAsync(It.IsAny<Transacao>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_CategoriaAmbas_ComReceita_DevePermitir()
    {
        var categoriaAmbas = new Categoria
        {
            Descricao = "Investimentos",
            Finalidade = Categoria.EFinalidade.Ambas
        };
        var adulto = new Pessoa { Nome = "Maria", DataNascimento = new DateTime(1985, 1, 1) };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoriaAmbas);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Dividendos",
            Valor = 200m,
            Tipo = Transacao.ETipo.Receita,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        await _service.CreateAsync(dto);

        _mockTransacaoRepo.Verify(r => r.AddAsync(It.IsAny<Transacao>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_CategoriaInexistente_DeveLancarArgumentException()
    {
        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Categoria?)null);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Teste",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Categoria não encontrada*");
    }

    [Fact]
    public async Task CreateAsync_PessoaInexistente_DeveLancarArgumentException()
    {
        var categoria = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };
        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoria);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Pessoa?)null);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Teste",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Pessoa não encontrada*");
    }

    [Fact]
    public async Task CreateAsync_Retorno_DeveTerDataPreenchida()
    {
        // BUG-001: CreateAsync não inclui Data no DTO retornado — sempre volta 0001-01-01
        var categoria = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };
        var adulto = new Pessoa { Nome = "João", DataNascimento = new DateTime(1990, 1, 1) };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoria);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dataEsperada = new DateTime(2024, 6, 15);
        var dto = new CreateTransacaoDto
        {
            Descricao = "Supermercado",
            Valor = 150m,
            Tipo = Transacao.ETipo.Despesa,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = dataEsperada
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Data.Should().Be(dataEsperada);
    }

    [Fact]
    public async Task CreateAsync_DadosValidos_DeveRetornarTransacaoCompleta()
    {
        var categoria = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };
        var adulto = new Pessoa
        {
            Nome = "Maria Silva",
            DataNascimento = new DateTime(1985, 5, 10)
        };

        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(categoria);
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(adulto);
        _mockTransacaoRepo.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Salário mensal",
            Valor = 3000m,
            Tipo = Transacao.ETipo.Receita,
            CategoriaId = Guid.NewGuid(),
            PessoaId = Guid.NewGuid(),
            Data = DateTime.Today
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Should().NotBeNull();
        resultado.Descricao.Should().Be("Salário mensal");
        resultado.Valor.Should().Be(3000m);
        resultado.Tipo.Should().Be(Transacao.ETipo.Receita);
        resultado.CategoriaDescricao.Should().Be("Salário");
        resultado.PessoaNome.Should().Be("Maria Silva");
        resultado.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_ComIdInexistente_DeveRetornarNull()
    {
        _mockTransacaoRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Transacao?)null);

        var resultado = await _service.GetByIdAsync(Guid.NewGuid());

        resultado.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_DeveChamarRepositorioComPaginacao()
    {
        var pagedResult = new PagedResult<TransacaoDto>
        {
            Items = new List<TransacaoDto>(),
            TotalCount = 0,
            Page = 1,
            PageSize = 20
        };

        _mockTransacaoRepo
            .Setup(r => r.GetPagedAsync<TransacaoDto>(
                It.IsAny<PagedRequest?>(),
                It.IsAny<ISpecification<Transacao, TransacaoDto>?>()))
            .ReturnsAsync(pagedResult);

        var resultado = await _service.GetAllAsync(new PagedRequest { Page = 1, PageSize = 20 });

        resultado.Should().NotBeNull();
        resultado.Items.Should().BeEmpty();
    }
}
