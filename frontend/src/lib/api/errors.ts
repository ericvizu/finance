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
  [
    /^Account has credit card settings; remove them before changing the type\.$/,
    "Esse cartão tem limite e datas salvos: tire esses dados antes de trocar o tipo.",
  ],
  [/^Credit card settings need an account of type CreditCard\.$/, "Limite e datas só valem para cartão de crédito."],
  [/^Credit limit must be greater than zero\.$/, "O limite precisa ser maior que zero."],
  [/^Due day must be between 1 and 31\.$/, "O vencimento vai do dia 1 ao 31."],
  [/^Closing days before due must be between 1 and 28\.$/, "O fechamento vai de 1 a 28 dias antes do vencimento."],
  [
    /^Account has transfers and cannot become a person account\.$/,
    "Essa conta tem transferências, então não pode virar uma pessoa.",
  ],
  [/^Source and destination accounts must be different\.$/, "Escolha contas diferentes para a origem e o destino."],
  [
    /^A transfer can't be between two person accounts\.$/,
    "Transferência não pode ser entre duas pessoas: uma das contas tem que ser sua.",
  ],
  [/^Pix key must be up to 140 characters\.$/, "A chave pix pode ter até 140 caracteres."],
  [/^Transfer not found\.$/, "Transferência não encontrada."],
  [/^Invoice not found\.$/, "Fatura não encontrada."],
  [
    /^This expense is an installment of a purchase; change the purchase instead\.$/,
    "Essa despesa é uma parcela: altere ou exclua pela compra parcelada.",
  ],
  [/^Installment not found\.$/, "Compra parcelada não encontrada."],
  [
    /^Number of installments must be between (\d+) and (\d+)\.$/,
    (min, max) => `O parcelamento vai de ${min} a ${max} vezes.`,
  ],
  [
    /^Total amount must be at least one cent per installment\.$/,
    "O total precisa ter pelo menos um centavo por parcela.",
  ],
  [/^Due date must be after the closing date\.$/, "O vencimento precisa ser depois do fechamento."],
  [
    /^Closing date must be after the previous invoice's closing and before the next one's\.$/,
    "O fechamento precisa ficar entre o da fatura anterior e o da próxima.",
  ],
  [
    /^Due date must be after the previous invoice's due date and before the next one's\.$/,
    "O vencimento precisa ficar entre o da fatura anterior e o da próxima.",
  ],
  [/^This invoice has nothing left to pay\.$/, "Essa fatura não tem mais nada a pagar."],
  [/^Closing date is mandatory\.$/, "Informe o fechamento."],
  [/^Due date is mandatory\.$/, "Informe o vencimento."],
  [/^Source account ID is mandatory\.$/, "Escolha de onde sai o pagamento."],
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
  [
    /^This salary has payslips and can't be deleted/,
    "Esse salário tem holerites, então não pode ser excluído: ponha a data de fim.",
  ],
  [
    /^There is already a payslip of this salary for (\d{2})\/(\d{4})\.$/,
    (month, year) => `Já existe um holerite desse salário em ${month}/${year}: abra ele na lista.`,
  ],
  [
    /^The payslip month must be within the salary period\.$/,
    "O mês do holerite precisa estar dentro do período do salário.",
  ],
  [/^The net can't be received in a Person account\.$/, "O líquido não pode cair numa conta de pessoa."],
  [
    /^The net must be greater than zero; with these items it would be (-?[\d.,]+)\.$/,
    (net) => `O líquido precisa ser maior que zero; com essas linhas ficaria ${reais(net)}.`,
  ],
  [/^An advance needs the number of months/, "Informe em quantos meses o adiantamento será descontado."],
  [/^An advance can only be paid back in a later month\.$/, "Um adiantamento só é descontado nos meses seguintes."],
  [
    /^Repayments of '(.+)' exceed what is left of the advance \(([\d.,]+)\)\.$/,
    (advance, left) => `Os descontos de “${advance}” passam do que falta do adiantamento (${reais(left)}).`,
  ],
  [
    /^The advance '(.+)' was already paid back in a later payslip and can't be removed\.$/,
    (advance) => `O adiantamento “${advance}” já foi descontado em holerites seguintes: não pode sair.`,
  ],
  [
    /^The advance '(.+)' can't be lower than what was already paid back \(([\d.,]+)\)\.$/,
    (advance, paid) => `O adiantamento “${advance}” não pode ficar abaixo do que já foi descontado (${reais(paid)}).`,
  ],
  [
    /^This payslip has an advance already paid back in a later payslip; remove those repayments first\.$/,
    "Esse holerite tem um adiantamento já descontado nos meses seguintes: exclua esses descontos antes.",
  ],
  [
    /^This payslip has an advance already paid back in a later payslip, so its month can't change\.$/,
    "Esse holerite tem um adiantamento já descontado nos meses seguintes, então o mês não pode mudar.",
  ],
  [
    /^An installment can't be refunded; change the purchase instead\.$/,
    "Parcela não tem estorno: altere a compra parcelada.",
  ],
  [/^This expense was already fully refunded\.$/, "Essa despesa já foi estornada por inteiro."],
  [
    /^The refund can't be more than what is left to refund \(([\d.,]+)\)\.$/,
    (left) => `O estorno não pode passar do que falta estornar (${reais(left)}).`,
  ],
  [/^A refund can't be dated before the expense\.$/, "O estorno não pode ter data anterior à despesa."],
  [/^Refund not found\.$/, "Estorno não encontrado."],
  [/^Expense not found\.$/, "Despesa não encontrada."],
  [
    /^This income is a refund of an expense; change it in the refund\.$/,
    "Essa receita é um estorno de despesa: altere pelo painel do estorno.",
  ],
  [
    /^The amount can't be lower than what was already refunded \(([\d.,]+)\)\.$/,
    (refunded) => `O valor não pode ficar abaixo do que já foi estornado (${reais(refunded)}).`,
  ],
  [/^A savings goal needs an account of type Bank or Cash.$/, "Cofrinho é uma conta do tipo Conta ou Dinheiro."],
  [/^The target date can't be in a past month.$/, "O prazo não pode ser num mês que já passou."],
  [/^Target amount must be greater than zero.$/, "Informe uma meta maior que zero."],
  [/^Target amount is mandatory.$/, "Informe a meta."],
  [
    /^Account has a savings goal; remove it before changing the type.$/,
    "Essa conta é um cofrinho: tire a meta antes de mudar o tipo.",
  ],
  [/^Item description/, "Cada linha precisa de uma descrição (até 100 caracteres)."],
  [/^A payslip can have at most (\d+) items\.$/, (max) => `Um holerite pode ter no máximo ${max} linhas.`],
  [
    /^This income was generated by a payslip/,
    "Essa receita veio de um holerite: altere ou exclua pelo holerite, em Cadastros › Salário.",
  ],
  [/^This salary already has a recurring income.$/, "Esse salário já tem uma receita fixa: edite a que existe."],
  [/^Amount is mandatory when the recurring income/, "Informe o valor da receita fixa."],
  [
    /^A recurring income linked to a salary has no amount/,
    "A receita fixa de salário não tem valor: o holerite calcula o líquido.",
  ],
  [/^End month cannot be earlier than start month.$/, "O fim não pode ser antes do início."],
  [/^Day of month must be between/, "O dia do mês vai de 1 a 31."],
  // Importação
  [/^The file is empty.$/, "O arquivo está vazio."],
  [/^The file cannot exceed 2 MB.$/, "O arquivo pode ter no máximo 2 MB."],
  [/^Send a .csv or .xlsx file.$/, "Envie um arquivo .csv ou .xlsx."],
  [/^The .xlsx file could not be read.$/, "Não deu para ler esse .xlsx. Confira se ele abre no Excel."],
  [/^The file has no header.$/, "O arquivo não tem a linha dos títulos (Data, Valor, Conta…)."],
  [/^Missing columns: (.+).$/, (columns) => `Faltam as colunas ${columns} na primeira linha.`],
  [/^The file cannot have more than (d+) rows.$/, (rows) => `O arquivo pode ter no máximo ${rows} linhas.`],
  [/^Line (d+): account not found.$/, (line) => `Linha ${line}: a conta não existe mais.`],
  [/^Line (d+): category not found.$/, (line) => `Linha ${line}: a categoria não existe mais.`],
  [
    /^Line (d+): the category must be of type (Expense|Income).$/,
    (line, type) => `Linha ${line}: a categoria precisa ser de ${type === "Income" ? "receita" : "despesa"}.`,
  ],
  [/^Line (d+): type, date, amount/, (line) => `Linha ${line}: falta o tipo, a data, o valor ou a conta.`],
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
