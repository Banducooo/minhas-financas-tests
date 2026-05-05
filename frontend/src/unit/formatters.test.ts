import { describe, it, expect } from "vitest";

// Funções replicadas de formatters.ts
function formatCurrency(value: number): string {
  const currencyFormatter = new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
  });
  return currencyFormatter.format(value ?? 0);
}

function formatDate(date?: string | Date | null): string {
  if (!date) return "";
  const d = typeof date === "string" ? new Date(date) : date;
  return new Intl.DateTimeFormat("pt-BR").format(d);
}

function formatDateForInput(date?: string | Date | null): string {
  if (!date) return "";
  const d = typeof date === "string" ? new Date(date) : date;
  const yyyy = d.getFullYear();
  const mm = String(d.getMonth() + 1).padStart(2, "0");
  const dd = String(d.getDate()).padStart(2, "0");
  return `${yyyy}-${mm}-${dd}`;
}

describe("formatCurrency", () => {
  it("deve formatar valor positivo em BRL", () => {
    const resultado = formatCurrency(1500.5);
    expect(resultado).toContain("1.500");
    expect(resultado).toContain("50");
  });

  it("deve formatar zero", () => {
    const resultado = formatCurrency(0);
    expect(resultado).toContain("0");
  });

  it("deve formatar valor inteiro", () => {
    const resultado = formatCurrency(3000);
    expect(resultado).toContain("3.000");
  });

  it("deve incluir símbolo de moeda brasileira", () => {
    const resultado = formatCurrency(100);
    expect(resultado).toMatch(/R\$|BRL/);
  });

  it("deve tratar valor undefined como zero", () => {
    const resultado = formatCurrency(undefined as unknown as number);
    expect(resultado).toContain("0");
  });
});

describe("formatDate", () => {
  it("deve retornar string vazia para null", () => {
    expect(formatDate(null)).toBe("");
  });

  it("deve retornar string vazia para undefined", () => {
    expect(formatDate(undefined)).toBe("");
  });

  it("deve retornar string vazia para string vazia", () => {
    expect(formatDate("")).toBe("");
  });

  it("deve formatar objeto Date no padrão pt-BR (dd/mm/yyyy)", () => {
    const data = new Date("2024-06-15T12:00:00Z");
    const resultado = formatDate(data);
    expect(resultado).toMatch(/\d{1,2}\/\d{1,2}\/\d{4}/);
  });

  it("deve formatar string de data corretamente", () => {
    const resultado = formatDate("2024-01-20T00:00:00");
    expect(resultado).toMatch(/\d{1,2}\/\d{1,2}\/\d{4}/);
  });

  it("deve retornar formato pt-BR dd/mm/yyyy e não mm/dd/yyyy", () => {
    const data = new Date(2024, 5, 15); // junho = mês 5 (0-indexed)
    const resultado = formatDate(data);
    expect(resultado).toMatch(/^1[45]\/0?6\/2024/);
  });
});

describe("formatDateForInput", () => {
  it("deve retornar string vazia para null", () => {
    expect(formatDateForInput(null)).toBe("");
  });

  it("deve retornar string vazia para undefined", () => {
    expect(formatDateForInput(undefined)).toBe("");
  });

  it("deve formatar data no formato yyyy-mm-dd para inputs HTML", () => {
    const data = new Date(2024, 5, 15);
    const resultado = formatDateForInput(data);
    expect(resultado).toBe("2024-06-15");
  });

  it("deve preencher mês com zero à esquerda", () => {
    const data = new Date(2024, 0, 5);
    const resultado = formatDateForInput(data);
    expect(resultado).toBe("2024-01-05");
  });

  it("deve preencher dia com zero à esquerda", () => {
    const data = new Date(2024, 11, 9);
    const resultado = formatDateForInput(data);
    expect(resultado).toBe("2024-12-09");
  });

  it("deve formatar string de data ISO corretamente", () => {
    const resultado = formatDateForInput("2024-03-20T00:00:00");
    expect(resultado).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });

  it("deve produzir formato compatível com input[type=date]", () => {
    const data = new Date(2023, 7, 25);
    const resultado = formatDateForInput(data);
    expect(resultado).toBe("2023-08-25");
  });
});

describe("normalizePagedResponse", () => {
  type RawPagedResponse<T> = {
    items?: T[];
    Items?: T[];
    total?: number;
    TotalCount?: number;
    page?: number;
    pageSize?: number;
  };

  function normalizePagedResponse<T>(raw: unknown): {
    items: T[];
    total: number;
    page: number;
    pageSize: number;
  } {
    if (Array.isArray(raw)) {
      return { items: raw, total: raw.length, page: 1, pageSize: raw.length };
    }
    if (raw && typeof raw === "object") {
      const obj = raw as RawPagedResponse<T>;
      const maybeItems = obj.items ?? obj.Items;
      const items = Array.isArray(maybeItems) ? maybeItems : [];
      const total = obj.total ?? obj.TotalCount ?? items.length;
      const page = obj.page ?? 1;
      const pageSize = obj.pageSize ?? (items.length || 10);
      return { items, total, page, pageSize };
    }
    return { items: [], total: 0, page: 1, pageSize: 10 };
  }

  it("deve normalizar array direto", () => {
    const resultado = normalizePagedResponse<string>(["a", "b", "c"]);
    expect(resultado.items).toHaveLength(3);
    expect(resultado.total).toBe(3);
    expect(resultado.page).toBe(1);
  });

  it("deve normalizar resposta paginada com items minúsculo", () => {
    const raw = { items: [{ id: 1 }], total: 1, page: 1, pageSize: 10 };
    const resultado = normalizePagedResponse(raw);
    expect(resultado.items).toHaveLength(1);
    expect(resultado.total).toBe(1);
  });

  it("deve normalizar resposta paginada com Items maiúsculo", () => {
    const raw = { Items: [{ id: 1 }, { id: 2 }], TotalCount: 2 };
    const resultado = normalizePagedResponse(raw);
    expect(resultado.items).toHaveLength(2);
    expect(resultado.total).toBe(2);
  });

  it("deve retornar lista vazia para null", () => {
    const resultado = normalizePagedResponse(null);
    expect(resultado.items).toHaveLength(0);
    expect(resultado.total).toBe(0);
  });

  it("deve retornar lista vazia para undefined", () => {
    const resultado = normalizePagedResponse(undefined);
    expect(resultado.items).toHaveLength(0);
  });

  it("deve retornar lista vazia para objeto sem items", () => {
    const resultado = normalizePagedResponse<string>({ total: 0, page: 1 });
    expect(resultado.items).toHaveLength(0);
  });
});
