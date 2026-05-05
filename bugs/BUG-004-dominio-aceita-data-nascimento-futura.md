# BUG-004: Entidade `Pessoa` aceita `DataNascimento` futura e retorna `Idade` negativa

## Severidade
**Baixa** — a camada HTTP protege o sistema (a API rejeita datas futuras com 400), mas o domínio em si não valida a regra, criando uma proteção incompleta.

## Localização
**Arquivo:** `api/MinhasFinancas.Domain/Entities/Pessoa.cs`
**Propriedade:** `DataNascimento` / método `CalcularIdade()`

## Descrição

A entidade `Pessoa` não valida se `DataNascimento` é uma data no futuro. Ao instanciar uma `Pessoa` com data futura diretamente no domínio, `Idade` retorna um valor negativo sem nenhuma exceção ou aviso.

A proteção hoje existe apenas na camada HTTP via validação de DTO no controller, que rejeita datas futuras com `400 Bad Request`. Porém, qualquer código que instancie `Pessoa` diretamente (testes, seeds, integrações futuras) pode criar um estado inválido no domínio sem perceber.

## Comportamento Atual

```csharp
var pessoa = new Pessoa
{
    Nome = "Futuro",
    DataNascimento = DateTime.Today.AddDays(1)  // data futura
};

Console.WriteLine(pessoa.Idade);  // → -1 (ou valor negativo)
```

## Comportamento Esperado

```csharp
// Opção A: lançar exceção ao atribuir
var pessoa = new Pessoa { DataNascimento = DateTime.Today.AddDays(1) };
// → ArgumentException: "DataNascimento não pode ser uma data futura."

// Opção B: CalcularIdade() retornar 0 como mínimo
pessoa.Idade.Should().BeGreaterThanOrEqualTo(0);
```

## Contraste com a Camada HTTP

A API protege corretamente na entrada:

```csharp
// PessoasController / DTO validation:
// POST /api/v1.0/pessoas com dataNascimento futura → 400 Bad Request ✅
```

Mas o domínio não tem a mesma garantia internamente.

## Teste que Documenta o Bug

- `PessoaTests.Idade_ComDataFutura_RetornaValorNegativo_DocumentandoBug004` (Unitário)

Este teste **passa** enquanto o bug existir (documenta o comportamento atual). Deve ser atualizado para falhar/passar quando o domínio for corrigido.

## Correção Sugerida

Adicionar validação no setter de `DataNascimento`:

```csharp
private DateTime _dataNascimento;
public DateTime DataNascimento
{
    get => _dataNascimento;
    set
    {
        if (value > DateTime.Today)
            throw new ArgumentException("DataNascimento não pode ser uma data futura.");
        _dataNascimento = value;
    }
}
```
