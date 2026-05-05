# BUG-001: Campo `Data` ausente na resposta de criação de Transação

## Severidade
**Alta** — o campo `Data` é informação essencial de uma transação financeira e não retorna na criação.

## Localização
**Arquivo:** `api/MinhasFinancas.Application/Services/TransacaoService.cs`
**Método:** `CreateAsync(CreateTransacaoDto dto)` — linhas 100–112

## Descrição

Ao criar uma nova transação via `POST /api/v1.0/transacoes`, o `TransacaoService.CreateAsync` retorna um `TransacaoDto` sem incluir o campo `Data`. O campo `Data` fica com o valor padrão `DateTime.MinValue` = `0001-01-01T00:00:00`.

## Código com o Problema

```csharp
// TransacaoService.cs - método CreateAsync (trecho final)
return new TransacaoDto
{
    Id = transacao.Id,
    Descricao = transacao.Descricao,
    Valor = transacao.Valor,
    Tipo = transacao.Tipo,
    CategoriaId = transacao.CategoriaId,
    CategoriaDescricao = transacao.Categoria?.Descricao ?? string.Empty,
    PessoaId = transacao.PessoaId,
    PessoaNome = transacao.Pessoa?.Nome ?? string.Empty
    // ❌ Data ausente!
};
```

Compare com o método `GetByIdAsync` que inclui `Data` corretamente:

```csharp
// TransacaoService.cs - método GetByIdAsync
return new TransacaoDto
{
    ...
    Data = transacao.Data,  // ✅ Presente aqui
    ...
};
```

## Impacto

- A resposta do `POST /api/v1.0/transacoes` retorna `data: "0001-01-01T00:00:00"` independente da data informada.
- O frontend recebe a data errada no momento do cadastro.
- Se o frontend atualiza a UI com a resposta de criação (sem recarregar), a data exibida estará incorreta.
- Um `GET` posterior pelo ID retorna a data correta (o dado é salvo corretamente no banco).

## Reprodução

```bash
curl -X POST http://localhost:5000/api/v1.0/transacoes \
  -H "Content-Type: application/json" \
  -d '{
    "descricao": "Compra supermercado",
    "valor": 150.00,
    "tipo": 0,
    "categoriaId": "<id-categoria-despesa>",
    "pessoaId": "<id-adulto>",
    "data": "2024-06-15T00:00:00"
  }'

# Resposta incorreta recebida:
# { ..., "data": "0001-01-01T00:00:00", ... }
# Esperado:
# { ..., "data": "2024-06-15T00:00:00", ... }
```

## Correção Sugerida

Adicionar `Data = transacao.Data` ao objeto retornado no método `CreateAsync`:

```csharp
return new TransacaoDto
{
    Id = transacao.Id,
    Descricao = transacao.Descricao,
    Valor = transacao.Valor,
    Tipo = transacao.Tipo,
    Data = transacao.Data,  // ✅ Adicionar esta linha
    CategoriaId = transacao.CategoriaId,
    CategoriaDescricao = transacao.Categoria?.Descricao ?? string.Empty,
    PessoaId = transacao.PessoaId,
    PessoaNome = transacao.Pessoa?.Nome ?? string.Empty
};
```

## Testes que Detectam este Bug

- `TransacaoServiceTests.CreateAsync_Retorno_DeveTerDataPreenchida` (Unitário)
- `TransacoesApiTests.Create_Resposta_DeveConterDataCorreta_DocumentandoBug001` (Integração)
- `transacoes.spec.ts: resposta de criação de transação deve incluir o campo Data` (E2E)
