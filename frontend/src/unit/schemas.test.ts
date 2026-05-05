import { describe, it, expect } from "vitest";
import { z } from "zod";

// Schemas e enums replicados de schemas.ts para isolar os testes da aplicação
enum TipoTransacao {
  Despesa = "despesa",
  Receita = "receita",
}

enum Finalidade {
  Despesa = "despesa",
  Receita = "receita",
  Ambas = "ambas",
}

// Schema para Pessoa
const pessoaSchema = z.object({
  nome: z
    .string()
    .min(1, "Nome é obrigatório")
    .max(200, "Nome deve ter no máximo 200 caracteres"),
  dataNascimento: z.date({ required_error: "Data de nascimento é obrigatória" } as never),
});

// Schema para Categoria
const categoriaSchema = z.object({
  descricao: z
    .string()
    .min(1, "Descrição é obrigatória")
    .max(200, "Descrição deve ter no máximo 200 caracteres"),
  finalidade: z.nativeEnum(Finalidade),
});

// Schema para Transação
const transacaoSchema = z.object({
  descricao: z
    .string()
    .min(1, "Descrição é obrigatória")
    .max(200, "Descrição deve ter no máximo 200 caracteres"),
  valor: z.number().positive("Valor deve ser positivo"),
  tipo: z.nativeEnum(TipoTransacao),
  categoriaId: z.string().min(1, "Categoria é obrigatória"),
  pessoaId: z.string().min(1, "Pessoa é obrigatória"),
  data: z.date({ required_error: "Data da transação é obrigatória" } as never),
});

describe("pessoaSchema", () => {
  it("deve aceitar dados válidos", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "João Silva",
      dataNascimento: new Date("1990-01-01"),
    });
    expect(resultado.success).toBe(true);
  });

  it("deve rejeitar nome vazio", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "",
      dataNascimento: new Date("1990-01-01"),
    });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      const nomeError = resultado.error.issues.find((i) => i.path.includes("nome"));
      expect(nomeError?.message).toContain("obrigatório");
    }
  });

  it("deve rejeitar nome com mais de 200 caracteres", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "A".repeat(201),
      dataNascimento: new Date("1990-01-01"),
    });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      const nomeError = resultado.error.issues.find((i) => i.path.includes("nome"));
      expect(nomeError?.message).toContain("200");
    }
  });

  it("deve aceitar nome com exatamente 200 caracteres", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "A".repeat(200),
      dataNascimento: new Date("1990-01-01"),
    });
    expect(resultado.success).toBe(true);
  });

  it("deve rejeitar data de nascimento inválida (não é Date)", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "João",
      dataNascimento: "não é uma data",
    });
    expect(resultado.success).toBe(false);
  });

  it("deve aceitar nome com 1 caractere", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "A",
      dataNascimento: new Date("1990-01-01"),
    });
    expect(resultado.success).toBe(true);
  });
});

describe("categoriaSchema", () => {
  it("deve aceitar categoria de despesa", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Alimentação",
      finalidade: Finalidade.Despesa,
    });
    expect(resultado.success).toBe(true);
  });

  it("deve aceitar categoria de receita", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Salário",
      finalidade: Finalidade.Receita,
    });
    expect(resultado.success).toBe(true);
  });

  it("deve aceitar categoria de finalidade ambas", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Investimentos",
      finalidade: Finalidade.Ambas,
    });
    expect(resultado.success).toBe(true);
  });

  it("deve rejeitar descrição vazia", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "",
      finalidade: Finalidade.Despesa,
    });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      const err = resultado.error.issues.find((i) => i.path.includes("descricao"));
      expect(err?.message).toContain("obrigatória");
    }
  });

  it("deve rejeitar descrição com mais de 200 caracteres", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "X".repeat(201),
      finalidade: Finalidade.Despesa,
    });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar finalidade inválida", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Categoria",
      finalidade: "invalido",
    });
    expect(resultado.success).toBe(false);
  });

  it("deve aceitar todas as finalidades válidas", () => {
    const finalidades = [Finalidade.Despesa, Finalidade.Receita, Finalidade.Ambas];
    finalidades.forEach((finalidade) => {
      const resultado = categoriaSchema.safeParse({ descricao: "Teste", finalidade });
      expect(resultado.success).toBe(true);
    });
  });
});

describe("transacaoSchema", () => {
  const dadosValidos = {
    descricao: "Compra supermercado",
    valor: 150.0,
    tipo: TipoTransacao.Despesa,
    categoriaId: "some-uuid",
    pessoaId: "another-uuid",
    data: new Date("2024-06-15"),
  };

  it("deve aceitar transação de despesa válida", () => {
    const resultado = transacaoSchema.safeParse(dadosValidos);
    expect(resultado.success).toBe(true);
  });

  it("deve aceitar transação de receita válida", () => {
    const resultado = transacaoSchema.safeParse({
      ...dadosValidos,
      tipo: TipoTransacao.Receita,
      valor: 3000.0,
    });
    expect(resultado.success).toBe(true);
  });

  it("deve rejeitar valor zero", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, valor: 0 });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      const err = resultado.error.issues.find((i) => i.path.includes("valor"));
      expect(err?.message).toContain("positivo");
    }
  });

  it("deve rejeitar valor negativo", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, valor: -50 });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar descrição vazia", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, descricao: "" });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar descrição com mais de 200 caracteres", () => {
    const resultado = transacaoSchema.safeParse({
      ...dadosValidos,
      descricao: "A".repeat(201),
    });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar categoriaId vazio", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, categoriaId: "" });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar pessoaId vazio", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, pessoaId: "" });
    expect(resultado.success).toBe(false);
  });

  it("deve rejeitar tipo inválido", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, tipo: "outro" });
    expect(resultado.success).toBe(false);
  });

  it("deve aceitar valor de 0.01 (mínimo positivo)", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, valor: 0.01 });
    expect(resultado.success).toBe(true);
  });
});
