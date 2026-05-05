# BUG-002: Violações de regras de negócio retornam HTTP 500 em vez de HTTP 400

## Severidade
**Alta** — o cliente recebe uma resposta de servidor catastrófico (`500 Internal Server Error`) quando deveria receber um erro semântico de validação (`400 Bad Request`).

## Localização
**Arquivo:** `api/MinhasFinancas.API/Controllers/TransacoesController.cs`
**Método:** `Create([FromBody] CreateTransacaoDto dto)` — linha 73

## Descrição

O `TransacoesController.Create` captura apenas `ArgumentException`, mas as regras de negócio do domínio lançam `InvalidOperationException` em dois cenários:

1. **Menor de 18 anos tentando registrar uma Receita**
2. **Uso de categoria com finalidade incompatível com o tipo da transação**
   - Categoria `Despesa` usada para transação `Receita`
   - Categoria `Receita` usada para transação `Despesa`

Como `InvalidOperationException` não é capturada, ela propaga para o `ExceptionMiddleware`, que devolve `500 Internal Server Error`.

## Código com o Problema

```csharp
// TransacoesController.cs
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateTransacaoDto dto)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    try
    {
        var transacao = await _transacaoService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = transacao.Id }, transacao);
    }
    catch (ArgumentException ex)
    {
        return BadRequest(ex.Message);  // ✅ Captura apenas ArgumentException
    }
    // ❌ InvalidOperationException NÃO é capturada!
}
```

## Domínio que Lança as Exceções

```csharp
// Transacao.cs - setter de Categoria
if (!value.PermiteTipo(Tipo))
{
    throw new InvalidOperationException(  // ← Esta não é capturada pelo controller
        Tipo == ETipo.Despesa
            ? "Não é possível registrar despesa em categoria de receita."
            : "Não é possível registrar receita em categoria de despesa.");
}

// Transacao.cs - setter de Pessoa
if (Tipo == ETipo.Receita && !value.EhMaiorDeIdade())
{
    throw new InvalidOperationException(  // ← Esta também não é capturada
        "Menores de 18 anos não podem registrar receitas.");
}
```

## Impacto

- O cliente (frontend/API consumer) recebe `500 Internal Server Error` quando tenta violar regras de negócio.
- Isso é semanticamente incorreto: o erro é do cliente (input inválido), não do servidor.
- O `ExceptionMiddleware` faz log do erro como se fosse um crash, poluindo os logs de erro.
- A mensagem de erro útil (`"Menores de 18 anos..."`) é retornada no campo `detailed` da resposta 500, mas não no campo adequado de um 400.

## Reprodução

```bash
# Caso 1: Menor tentando registrar receita
curl -X POST http://localhost:5000/api/v1.0/transacoes \
  -H "Content-Type: application/json" \
  -d '{
    "descricao": "Mesada",
    "valor": 100.00,
    "tipo": 1,
    "categoriaId": "<id-categoria-receita>",
    "pessoaId": "<id-menor-de-idade>",
    "data": "2024-06-15T00:00:00"
  }'
# Resultado: HTTP 500 (deveria ser HTTP 400)

# Caso 2: Categoria incompatível
curl -X POST http://localhost:5000/api/v1.0/transacoes \
  -H "Content-Type: application/json" \
  -d '{
    "descricao": "Erro categoria",
    "valor": 100.00,
    "tipo": 1,
    "categoriaId": "<id-categoria-despesa>",
    "pessoaId": "<id-adulto>",
    "data": "2024-06-15T00:00:00"
  }'
# Resultado: HTTP 500 (deveria ser HTTP 400)
```

## Correção Sugerida

Adicionar captura de `InvalidOperationException` no controller:

```csharp
try
{
    var transacao = await _transacaoService.CreateAsync(dto);
    return CreatedAtAction(nameof(GetById), new { id = transacao.Id }, transacao);
}
catch (ArgumentException ex)
{
    return BadRequest(ex.Message);
}
catch (InvalidOperationException ex)  // ✅ Adicionar este bloco
{
    return BadRequest(ex.Message);
}
```

## Testes que Detectam este Bug

- `TransacoesApiTests.Create_ReceitaParaMenorDeIdade_DeveRetornar400_DocumentandoBug002` (Integração)
- `TransacoesApiTests.Create_CategoriaDespesaComTipoReceita_DeveRetornar400_DocumentandoBug002` (Integração)
- `TransacoesApiTests.Create_CategoriaReceitaComTipoDespesa_DeveRetornar400_DocumentandoBug002` (Integração)
- `transacoes.spec.ts: menor de idade NÃO pode criar transação de receita` (E2E)
- `transacoes.spec.ts: categoria de despesa NÃO pode ser usada para receita` (E2E)
