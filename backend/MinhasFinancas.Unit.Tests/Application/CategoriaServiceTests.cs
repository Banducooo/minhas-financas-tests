using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Domain.ValueObjects;
using Moq;

namespace MinhasFinancas.Unit.Tests.Application;

public class CategoriaServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUoW;
    private readonly Mock<ICategoriaRepository> _mockCatRepo;
    private readonly CategoriaService _service;

    public CategoriaServiceTests()
    {
        _mockUoW = new Mock<IUnitOfWork>();
        _mockCatRepo = new Mock<ICategoriaRepository>();
        _mockUoW.Setup(u => u.Categorias).Returns(_mockCatRepo.Object);
        _service = new CategoriaService(_mockUoW.Object);
    }

    [Fact]
    public async Task CreateAsync_ComDespesa_DeveRetornarCategoriaCorreta()
    {
        _mockCatRepo.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreateCategoriaDto
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Should().NotBeNull();
        resultado.Descricao.Should().Be("Alimentação");
        resultado.Finalidade.Should().Be(Categoria.EFinalidade.Despesa);
        resultado.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_ComReceita_DeveRetornarCategoriaCorreta()
    {
        _mockCatRepo.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreateCategoriaDto
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Finalidade.Should().Be(Categoria.EFinalidade.Receita);
    }

    [Fact]
    public async Task CreateAsync_ComAmbas_DeveRetornarCategoriaCorreta()
    {
        _mockCatRepo.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreateCategoriaDto
        {
            Descricao = "Investimentos",
            Finalidade = Categoria.EFinalidade.Ambas
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Finalidade.Should().Be(Categoria.EFinalidade.Ambas);
    }

    [Fact]
    public async Task CreateAsync_ComDtoNulo_DeveLancarArgumentNullException()
    {
        var act = async () => await _service.CreateAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task CreateAsync_DeveChamarAddAsyncESaveChanges()
    {
        _mockCatRepo.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreateCategoriaDto { Descricao = "Teste", Finalidade = Categoria.EFinalidade.Despesa };

        await _service.CreateAsync(dto);

        _mockCatRepo.Verify(r => r.AddAsync(It.IsAny<Categoria>()), Times.Once);
        _mockUoW.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ComIdExistente_DeveRetornarCategoria()
    {
        var id = Guid.NewGuid();
        var categoria = new Categoria
        {
            Id = id,
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };
        _mockCatRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(categoria);

        var resultado = await _service.GetByIdAsync(id);

        resultado.Should().NotBeNull();
        resultado!.Id.Should().Be(id);
        resultado.Descricao.Should().Be("Alimentação");
    }

    [Fact]
    public async Task GetByIdAsync_ComIdInexistente_DeveRetornarNull()
    {
        _mockCatRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Categoria?)null);

        var resultado = await _service.GetByIdAsync(Guid.NewGuid());

        resultado.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_DeveChamarRepositorioComPaginacao()
    {
        var pagedResult = new PagedResult<CategoriaDto>
        {
            Items = new List<CategoriaDto>(),
            TotalCount = 0,
            Page = 1,
            PageSize = 10
        };

        _mockCatRepo
            .Setup(r => r.GetPagedAsync<CategoriaDto>(It.IsAny<PagedRequest?>(), It.IsAny<ISpecification<Categoria, CategoriaDto>?>()))
            .ReturnsAsync(pagedResult);

        var resultado = await _service.GetAllAsync(new PagedRequest { Page = 1, PageSize = 10 });

        resultado.Should().NotBeNull();
    }
}
