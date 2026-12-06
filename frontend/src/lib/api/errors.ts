// Erros da API: a resposta vem em ProblemDetails (title, detail, errors) com textos em inglês;
// aqui eles viram mensagens em português para a tela.

import { formatCents } from "../money";

export class ApiError extends Error {
  readonly status: number;
  readonly body: unknown;

  constructor(status: number, body: unknown) {
    super(`API error ${status}`);
    this.status = status;
    this.body = body;
  }
}

type ApiResult<T> = { data?: T; error?: unknown; response: Response };

// Resultado do openapi-fetch → dado, ou ApiError (falha de rede vira status 0)
export async function unwrap<T>(request: Promise<ApiResult<T>>): Promise<T> {
  let result: ApiResult<T>;
  try {
    result = await request;
  } catch {
    throw new ApiError(0, null);
  }
  if (result.error !== undefined || !result.response.ok) throw new ApiError(result.response.status, result.error);
  return result.data as T;
}

// Mensagens conhecidas do backend (detail das exceções e erros de validação)
const KNOWN: [RegExp, string | ((...groups: string[]) => string)][] = [
  [/^Account with this name already exists\.$/, "Já existe uma conta com esse nome."],
  [/^Account has transactions and cannot be deleted\.$/, "Essa conta tem lançamentos, então não pode ser excluída."],
  [/^Category with this name and type already exists\.$/, "Já existe uma categoria com esse nome."],
  [
    /^Category has subcategories; move or delete them first\.$/,
    "Esse grupo tem subcategorias: mova ou exclua elas antes.",
  ],
  [/^A category can't be its own group\.$/, "Uma categoria não pode ser o próprio grupo."],
  [/^Group not found\.$/, "Grupo não encontrado."],
  [/^The group must have the same type as the category\.$/, "O grupo precisa ser do mesmo tipo da categoria."],
  [/^A subcategory can't be used as a group\.$/, "Uma subcategoria não pode ser usada como grupo."],
  [
    /^A category with subcategories can't go inside a group\.$/,
    "Um grupo com subcategorias não pode entrar em outro grupo.",
  ],
  [
    /^Alias '(.+)' is already used by category '(.+)'\.$/,
    (alias, category) => `O apelido “${alias}” já é usado pela categoria ${category}.`,
  ],
  [/^A category can have at most (\d+) aliases\.$/, (max) => `Uma categoria pode ter no máximo ${max} apelidos.`],
  [/^Each alias must have 1 to (\d+) characters\.$/, (max) => `Cada apelido precisa ter de 1 a ${max} caracteres.`],
  [/^End date cannot be earlier than start date\.$/, "O fim não pode ser antes do início."],
  [
    /name must be between (\d+) and (\d+) characters\.$/,
    (min, max) => `O nome precisa ter de ${min} a ${max} caracteres.`,
  ],
  [/amount must be greater than zero\.$/, "O valor precisa ser maior que zero."],
  [/^Color must be a hex value/, "Cor inválida."],
  [/^An expense split needs at least (\d+) items\.$/, (min) => `Uma compra mista precisa de pelo menos ${min} itens.`],
  [/^An expense can have at most (\d+) items\.$/, (max) => `Uma compra mista pode ter no máximo ${max} itens.`],
  [
    /^An expense with items can.t have its own category/,
    "Uma compra com itens não tem categoria própria: cada item tem a sua.",
  ],
  [
    /^Items must add up to the expense amount \(([\d.,]+)\); they add up to ([\d.,]+)\.$/,
    (total, sum) => `Os itens somam ${reais(sum)}, mas o total é ${reais(total)}.`,
  ],
  [/^Item category is mandatory\.$/, "Escolha a categoria de cada item."],
  [/^Item amount is mandatory\.$/, "Informe o valor de cada item."],
  [/^Item amount must be greater than zero\.$/, "O valor de cada item precisa ser maior que zero."],
  [
    /^Category must be of type (Expense|Income)\.$/,
    (type) => `A categoria precisa ser de ${type === "Expense" ? "despesa" : "receita"}.`,
  ],
  [/description cannot exceed (\d+) characters\.$/i, (max) => `A descrição pode ter até ${max} caracteres.`],
];

// "20.49" ou "20,49" (depende da cultura do servidor) → "R$ 20,49"
const reais = (value: string) => formatCents(Math.round(Number(value.replace(",", ".")) * 100));

function translate(message: string): string | null {
  for (const [pattern, text] of KNOWN) {
    const match = pattern.exec(message);
    if (match) return typeof text === "string" ? text : text(...match.slice(1));
  }
  return null;
}

// Texto do erro para mostrar ao usuário
export function errorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) return "Algo deu errado. Tente de novo.";
  if (error.status === 0) return "Sem conexão com o servidor. Confira se a API está rodando.";

  const body = error.body as { detail?: string; errors?: Record<string, string[]> } | string | null;
  const messages: string[] = [];
  if (typeof body === "string") messages.push(body);
  else if (body) {
    if (body.detail) messages.push(body.detail);
    for (const list of Object.values(body.errors ?? {})) messages.push(...list);
  }
  for (const message of messages) {
    const text = translate(message);
    if (text) return text;
  }

  if (error.status === 400) return "Confira os campos e tente de novo.";
  if (error.status === 404) return "Não encontrado: talvez já tenha sido excluído.";
  if (error.status === 409) return "Conflito com um registro que já existe.";
  return "Erro inesperado no servidor. Tente de novo.";
}
