using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Domain.ValueObjects;
using Moq;

namespace MinhasFinancas.Unit.Tests.Application;

public class PessoaServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUoW;
    private readonly Mock<IPessoaRepository> _mockPessoaRepo;
    private readonly PessoaService _service;

    public PessoaServiceTests()
    {
        _mockUoW = new Mock<IUnitOfWork>();
        _mockPessoaRepo = new Mock<IPessoaRepository>();
        _mockUoW.Setup(u => u.Pessoas).Returns(_mockPessoaRepo.Object);
        _service = new PessoaService(_mockUoW.Object);
    }

    [Fact]
    public async Task CreateAsync_ComDadosValidos_DeveRetornarPessoaCriada()
    {
        _mockPessoaRepo.Setup(r => r.AddAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreatePessoaDto
        {
            Nome = "Maria Silva",
            DataNascimento = new DateTime(1990, 5, 10)
        };

        var resultado = await _service.CreateAsync(dto);

        resultado.Should().NotBeNull();
        resultado.Nome.Should().Be("Maria Silva");
        resultado.DataNascimento.Should().Be(new DateTime(1990, 5, 10));
        resultado.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_DeveChamarAddAsyncESaveChanges()
    {
        _mockPessoaRepo.Setup(r => r.AddAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new CreatePessoaDto
        {
            Nome = "Carlos",
            DataNascimento = DateTime.Today.AddYears(-30)
        };

        await _service.CreateAsync(dto);

        _mockPessoaRepo.Verify(r => r.AddAsync(It.IsAny<Pessoa>()), Times.Once);
        _mockUoW.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ComDtoNulo_DeveLancarArgumentNullException()
    {
        var act = async () => await _service.CreateAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task GetByIdAsync_ComIdExistente_DeveRetornarPessoa()
    {
        var id = Guid.NewGuid();
        var pessoa = new Pessoa
        {
            Id = id,
            Nome = "João",
            DataNascimento = new DateTime(1985, 3, 20)
        };
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(pessoa);

        var resultado = await _service.GetByIdAsync(id);

        resultado.Should().NotBeNull();
        resultado!.Id.Should().Be(id);
        resultado.Nome.Should().Be("João");
    }

    [Fact]
    public async Task GetByIdAsync_ComIdInexistente_DeveRetornarNull()
    {
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Pessoa?)null);

        var resultado = await _service.GetByIdAsync(Guid.NewGuid());

        resultado.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ComIdInexistente_DeveLancarKeyNotFoundException()
    {
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Pessoa?)null);

        var dto = new UpdatePessoaDto { Nome = "Novo Nome", DataNascimento = DateTime.Today.AddYears(-25) };

        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Pessoa não encontrada*");
    }

    [Fact]
    public async Task UpdateAsync_ComDtoNulo_DeveLancarArgumentNullException()
    {
        var act = async () => await _service.UpdateAsync(Guid.NewGuid(), null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task UpdateAsync_ComDadosValidos_DeveAtualizarPessoa()
    {
        var id = Guid.NewGuid();
        var pessoa = new Pessoa { Id = id, Nome = "Nome Antigo", DataNascimento = DateTime.Today.AddYears(-30) };
        _mockPessoaRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(pessoa);
        _mockPessoaRepo.Setup(r => r.UpdateAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var dto = new UpdatePessoaDto { Nome = "Nome Novo", DataNascimento = new DateTime(1990, 1, 1) };

        await _service.UpdateAsync(id, dto);

        _mockPessoaRepo.Verify(r => r.UpdateAsync(It.Is<Pessoa>(p => p.Nome == "Nome Novo")), Times.Once);
        _mockUoW.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeveExecutarSemErro_MesmoSeIdInexistente()
    {
        // BUG-003: serviço deveria lançar KeyNotFoundException para ID inexistente
        _mockPessoaRepo.Setup(r => r.DeleteAsync(It.IsAny<Guid>())).Returns(Task.CompletedTask);
        _mockUoW.Setup(u => u.SaveChangesAsync()).ReturnsAsync(0);

        var act = async () => await _service.DeleteAsync(Guid.NewGuid());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task GetAllAsync_DeveChamarRepositorioComPaginacao()
    {
        var pageRequest = new PagedRequest { Page = 1, PageSize = 10 };
        var pagedResult = new PagedResult<PessoaDto>
        {
            Items = new List<PessoaDto>(),
            TotalCount = 0,
            Page = 1,
            PageSize = 10
        };

        _mockPessoaRepo
            .Setup(r => r.GetPagedAsync<PessoaDto>(It.IsAny<PagedRequest?>(), It.IsAny<ISpecification<Pessoa, PessoaDto>?>()))
            .ReturnsAsync(pagedResult);

        var resultado = await _service.GetAllAsync(pageRequest);

        resultado.Should().NotBeNull();
        resultado.Items.Should().BeEmpty();
    }
}
