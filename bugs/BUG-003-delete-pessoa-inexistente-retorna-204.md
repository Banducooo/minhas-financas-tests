# BUG-003: DELETE de Pessoa inexistente retorna HTTP 204 em vez de HTTP 404

## Severidade
**Média** — a API é semanticamente incorreta (idempotência pode ser desejada em alguns designs, mas o controller indica que tentará tratar como 404).

## Localização
**Arquivo:** `api/MinhasFinancas.Application/Services/PessoaService.cs`
**Método:** `DeleteAsync(Guid id)` — linha 116

**Arquivo:** `api/MinhasFinancas.Infrastructure/Repositories/RepositoryBase.cs`
**Método:** `DeleteAsync(Guid id)` — linha 116

## Descrição

Ao chamar `DELETE /api/v1.0/pessoas/{id}` com um ID inexistente, a API retorna `204 No Content` em vez de `404 Not Found`. O controller espera receber uma `KeyNotFoundException` para devolver 404, mas o serviço nunca lança essa exceção.

## Cadeia do Problema

### 1. PessoasController espera KeyNotFoundException:
```csharp
// PessoasController.cs
[HttpDelete("{id}")]
public async Task<IActionResult> Delete(Guid id)
{
    try
    {
        await _pessoaService.DeleteAsync(id);
        return NoContent();
    }
    catch (KeyNotFoundException)  // ← O controller ESPERA que o serviço lance isso
    {
        return NotFound();
    }
}
```

### 2. PessoaService nunca lança a exceção:
```csharp
// PessoaService.cs
public async Task DeleteAsync(Guid id)
{
    await _unitOfWork.Pessoas.DeleteAsync(id);  // ← Não verifica se existe
    await _unitOfWork.SaveChangesAsync();
}
```

### 3. RepositoryBase ignora IDs inexistentes silenciosamente:
```csharp
// RepositoryBase.cs
public async Task DeleteAsync(Guid id)
{
    var entity = await GetByIdAsync(id);
    if (entity != null)           // ← Apenas verifica, não lança exceção
    {
        _dbSet.Remove(entity);
    }
    // Se não existir: nada acontece, SaveChanges salva 0 registros, tudo OK
}
```

## Impacto

- `DELETE /api/v1.0/pessoas/{id-inexistente}` retorna `204` como se tivesse deletado com sucesso.
- O cliente não tem como distinguir "deletou com sucesso" de "tentou deletar algo inexistente".
- Viola o princípio REST de que 404 deve ser retornado quando o recurso não existe.
- Pode causar confusão em integrações que verificam o código de status para confirmar a exclusão.

## Reprodução

```bash
# Tentar deletar pessoa com ID que não existe
curl -X DELETE http://localhost:5000/api/v1.0/pessoas/00000000-0000-0000-0000-000000000000 \
  -v

# HTTP/1.1 204 No Content  ← Retornado
# Esperado: HTTP/1.1 404 Not Found
```

## Correção Sugerida

**Opção 1**: Verificar existência no serviço antes de deletar:

```csharp
// PessoaService.cs
public async Task DeleteAsync(Guid id)
{
    var pessoa = await _unitOfWork.Pessoas.GetByIdAsync(id);
    if (pessoa == null)
        throw new KeyNotFoundException("Pessoa não encontrada.");  // ✅

    await _unitOfWork.Pessoas.DeleteAsync(id);
    await _unitOfWork.SaveChangesAsync();
}
```

**Opção 2**: Fazer o repositório retornar indicação de sucesso:

```csharp
// RepositoryBase.cs
public async Task<bool> DeleteAsync(Guid id)
{
    var entity = await GetByIdAsync(id);
    if (entity == null) return false;  // ✅
    _dbSet.Remove(entity);
    return true;
}
```

## Testes que Detectam este Bug

- `PessoaServiceTests.DeleteAsync_DeveExecutarSemErro_MesmoSeIdInexistente` (Unitário - documenta comportamento atual)
- `PessoasApiTests.Delete_ComIdInexistente_DeveRetornar404_DocumentandoBug003` (Integração - FALHARÁ enquanto o bug existir)
