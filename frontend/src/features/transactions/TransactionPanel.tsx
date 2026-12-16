import { useState, type FormEvent } from "react";
import { Copy } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { useCategorySuggestion } from "./categorySuggestion";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { QuantityField } from "../../components/ui/QuantityField";
import { DateField } from "../../components/ui/DateField";
import { ConfirmDelete, ErrorState, InlineError, LoadingState } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { PanelActions, PanelNote, SidePanel } from "../../components/ui/SidePanel";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { formatDateTime, todayIso } from "../../lib/date";
import type { CategoryLookup } from "./categoryLookup";
import { signedText, TYPE_OPTIONS } from "./format";
import { itemsError, newItem, toItemInputs, type ItemDraft } from "./itemsDraft";
import { useTagLookup } from "../tags/tagLookup";
import { ItemsEditor, SplitLink } from "./ItemsEditor";
import { RefundSection } from "./RefundPanel";
import {
  OldNotDeletedError,
  lineKey,
  lineNet,
  useBulkUpdate,
  useDeleteTransactions,
  useSaveTransaction,
  useTransactionDetail,
  type BulkResult,
  type TransactionDetail,
  type TransactionLine,
  type EntryType,
} from "./transactionsApi";
import styles from "./TransactionPanel.module.css";

const MAX_DESCRIPTION = 255;

interface SharedProps {
  accountOptions: ComboOption[];
  categories: CategoryLookup;
  /** Fora da tabela não dá para escolher vários: o painel avisa */
  multiSelectNote: boolean;
  onClose: () => void;
}

export function IdlePanel() {
  return (
    <SidePanel title="Editar lançamento" idle>
      <PanelNote>
        Clique num lançamento para editar. Para selecionar vários, marque as caixas (passe o mouse na linha) ou use Ctrl
        + clique.
      </PanelNote>
    </SidePanel>
  );
}

// Um lançamento escolhido: carrega o completo (descrição, itens) e mostra o formulário
export function EditPanel({
  line,
  onSelect,
  ...shared
}: SharedProps & { line: TransactionLine & { type: EntryType }; onSelect: (key: string) => void }) {
  const detail = useTransactionDetail(line.type, line.id);
  return (
    <SidePanel title="Editar lançamento" badge="editando" onClose={shared.onClose}>
      {detail.isPending ? (
        <LoadingState />
      ) : detail.isError ? (
        <ErrorState message={errorMessage(detail.error)} onRetry={() => detail.refetch()} />
      ) : (
        <EditForm key={line.key} detail={detail.data} onSelect={onSelect} {...shared} />
      )}
    </SidePanel>
  );
}

function EditForm({
  detail,
  accountOptions,
  categories,
  multiSelectNote,
  onClose,
  onSelect,
}: SharedProps & { detail: TransactionDetail; onSelect: (key: string) => void }) {
  const [type, setType] = useState<EntryType>(detail.type);
  const [description, setDescription] = useState(detail.description);
  const [amount, setAmount] = useState<number | null>(detail.amount);
  const [categoryId, setCategoryId] = useState<string | null>(detail.categoryId);
  const [tagId, setTagId] = useState<string | null>(detail.tagId);
  // 1 (o padrão) aparece vazio
  const [quantity, setQuantity] = useState<number | null>(detail.quantity > 1 ? detail.quantity : null);
  const tags = useTagLookup();
  const [accountId, setAccountId] = useState<string | null>(detail.accountId);
  const suggestion = useCategorySuggestion(categories.options(type), categoryId, setCategoryId);
  const [date, setDate] = useState<string | null>(detail.date);
  // Compra mista: null = lançamento comum (com categoria própria)
  const [draftItems, setDraftItems] = useState<ItemDraft[] | null>(() =>
    detail.items.length > 0
      ? detail.items.map((i) => ({
          ...newItem(i.categoryId, i.amount, i.description ?? "", i.tagId, i.quantity > 1 ? i.quantity : null),
          key: i.id,
        }))
      : null,
  );
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const save = useSaveTransaction();
  const remove = useDeleteTransactions();

  // Itens só existem em despesa; virar receita deixa os itens para trás
  const items = type === "Expense" ? draftItems : null;
  const category = categories.get(categoryId);

  const errors = {
    amount: amount ? undefined : "Informe o valor.",
    items: items ? itemsError(items, amount) : undefined,
    account: accountId ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : date ? undefined : "Informe a data.",
    category: category && category.type !== type ? "Essa categoria é do outro tipo." : undefined,
    description: description.trim().length > MAX_DESCRIPTION ? `Até ${MAX_DESCRIPTION} caracteres.` : undefined,
  };
  const hasErrors = Object.values(errors).some(Boolean);

  const edit =
    <T,>(setter: (value: T) => void) =>
    (value: T) => {
      setter(value);
      setNotice(null);
    };

  function changeType(next: EntryType) {
    setType(next);
    setNotice(null);
    // A categoria é de um tipo só
    if (category && category.type !== next) setCategoryId(null);
  }

  const input = () => ({
    type,
    accountId: accountId!,
    categoryId: items ? null : categoryId,
    amount: amount!,
    description,
    date: date!,
    // Numa compra mista o marcador fica em cada item
    tagId: items || type !== "Expense" ? null : tagId,
    quantity: items || type !== "Expense" ? null : quantity,
  });

  // Itens a enviar ao salvar: os editados; [] tira os que existiam; undefined = sem itens
  const itemsToSave = () => (items ? toItemInputs(items) : detail.items.length > 0 ? [] : undefined);

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    remove.reset();
    if (hasErrors) return;
    // mutateAsync: trocar o tipo tira a linha antiga da lista e este formulário sai da tela antes do fim;
    // a promessa resolve mesmo assim (o callback do mutate não rodaria)
    save
      .mutateAsync({ original: { type: detail.type, id: detail.id }, input: { ...input(), items: itemsToSave() } })
      .then((saved) => {
        if (saved.type !== detail.type) onSelect(lineKey(saved.type, saved.id));
        else {
          setNotice("Salvo.");
          setSubmitted(false);
        }
      })
      .catch(() => {}); // o erro aparece pelo save.error
  }

  // Cópia com a data de hoje (o jeito comum de repetir um gasto), itens inclusive
  function duplicate() {
    setSubmitted(true);
    remove.reset();
    if (hasErrors) return;
    save
      .mutateAsync({
        input: {
          ...input(),
          date: todayIso(),
          items: items ? toItemInputs(items) : undefined,
        },
      })
      .then((copy) => onSelect(lineKey(copy.type, copy.id)))
      .catch(() => {});
  }

  const saveError =
    save.error instanceof OldNotDeletedError
      ? "O lançamento novo foi criado, mas o antigo não pôde ser excluído. Exclua o antigo na lista."
      : save.isError
        ? errorMessage(save.error)
        : null;

  return (
    <form onSubmit={submit} noValidate className={styles.form}>
      <FormGrid>
        <span className={styles.label}>Tipo</span>
        <span className={styles.control}>
          <SegmentedControl aria-label="Tipo" options={TYPE_OPTIONS} value={type} onChange={changeType} />
        </span>
        <TextField
          label="Descrição"
          value={description}
          onChange={edit((text: string) => {
            setDescription(text);
            if (!items) suggestion.describe(text);
          })}
          errorMessage={submitted ? errors.description : undefined}
        />
        <MoneyField
          label="Valor"
          value={amount}
          onChange={edit(setAmount)}
          isRequired
          errorMessage={submitted ? errors.amount : undefined}
        />
        {items ? (
          <>
            <span className={styles.label}>Categoria</span>
            <span className="muted">definida nos itens abaixo</span>
          </>
        ) : (
          <ComboBox
            label="Categoria"
            options={categories.options(type)}
            value={categoryId}
            onChange={edit(setCategoryId)}
            placeholder="Buscar categoria ou grupo…"
            description={suggestion.note}
            errorMessage={submitted ? errors.category : undefined}
          />
        )}
        {type === "Expense" && !items && (
          <ComboBox
            label="Marcador"
            options={tags.options}
            value={tagId}
            onChange={edit((next: string | null) => {
              setTagId(next);
              // Sem categoria ainda: vale a categoria padrão do marcador
              const fallback = tags.get(next)?.defaultCategoryId;
              if (!categoryId && fallback) setCategoryId(fallback);
            })}
            placeholder="Opcional (ex.: Coca)"
          />
        )}
        {type === "Expense" && !items && (
          <QuantityField label="Quantidade" value={quantity} onChange={edit(setQuantity)} amount={amount} />
        )}
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={accountId}
          onChange={edit(setAccountId)}
          placeholder="Buscar conta, cartão ou pessoa…"
          isRequired
          errorMessage={submitted ? errors.account : undefined}
        />
        <DateField
          label="Data"
          value={date}
          onChange={edit(setDate)}
          onPendingChange={setDatePending}
          isRequired
          errorMessage={submitted ? errors.date : undefined}
        />
      </FormGrid>

      {items ? (
        <ItemsEditor
          items={items}
          total={amount}
          categoryOptions={categories.options("Expense")}
          tagOptions={tags.options}
          tagDefaultCategory={(id) => tags.get(id)?.defaultCategoryId ?? null}
          onChange={edit(setDraftItems)}
          onRemoveAll={() => edit(setDraftItems)(null)}
          errorMessage={submitted ? errors.items : undefined}
        />
      ) : (
        type === "Expense" && (
          <SplitLink
            onPress={() => {
              // Começa com a categoria que já estava escolhida
              edit(setDraftItems)([newItem(categoryId, amount, "", tagId, quantity), newItem()]);
              setCategoryId(null);
              setTagId(null);
              setQuantity(null);
            }}
          />
        )
      )}
      {detail.items.length > 0 && type === "Income" && (
        <PanelNote>Receitas não têm itens: ao salvar como receita, os itens desta despesa são apagados.</PanelNote>
      )}
      {detail.refundedAmount > 0 && type === "Income" && (
        <PanelNote>Ao virar receita, os estornos desta despesa são excluídos.</PanelNote>
      )}
      {detail.type === "Expense" && type === "Expense" && (
        <RefundSection expense={detail} accountOptions={accountOptions} />
      )}

      {saveError && <InlineError>{saveError}</InlineError>}
      <PanelActions>
        <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
          Salvar alterações
        </Button>
        <Button size="sm" onPress={duplicate} isDisabled={save.isPending}>
          <Copy size={14} aria-hidden />
          Duplicar
        </Button>
        <ConfirmDelete
          question="Excluir este lançamento?"
          isPending={remove.isPending}
          onConfirm={() => {
            save.reset();
            remove.mutate([{ type: detail.type, id: detail.id, key: lineKey(detail.type, detail.id) }], {
              onSuccess: (result) => {
                if (result.failed.length === 0) onClose();
              },
            });
          }}
        />
        {notice && !save.isPending && (
          <span className={styles.saved} role="status">
            {notice}
          </span>
        )}
      </PanelActions>
      {remove.data && remove.data.failed.length > 0 && (
        <InlineError>{errorMessage(remove.data.firstError)}</InlineError>
      )}
      {multiSelectNote && <PanelNote>Para selecionar vários lançamentos, use a visualização em tabela.</PanelNote>}
      <div className={styles.meta}>Criado em {formatDateTime(detail.createdAt)}</div>
    </form>
  );
}

// Vários escolhidos: categoria, conta e data em lote (vazio = manter), ou excluir todos
export function BulkPanel({ lines, accountOptions, categories, onClose }: SharedProps & { lines: TransactionLine[] }) {
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const [accountId, setAccountId] = useState<string | null>(null);
  const [date, setDate] = useState<string | null>(null);
  const [datePending, setDatePending] = useState(false);
  const [result, setResult] = useState<BulkResult | null>(null);
  const bulk = useBulkUpdate();
  const remove = useDeleteTransactions();

  const types = new Set(lines.map((l) => l.type));
  const oneType = types.size === 1 ? lines[0].type : null;
  const net = lines.reduce((sum, l) => sum + lineNet(l), 0);
  const nothingChosen = !categoryId && !accountId && !date;

  function apply() {
    if (nothingChosen || datePending) return;
    remove.reset();
    bulk.mutate(
      {
        lines,
        changes: { categoryId: categoryId ?? undefined, accountId: accountId ?? undefined, date: date ?? undefined },
      },
      { onSuccess: setResult },
    );
  }

  return (
    <SidePanel title="Edição em lote" badge={`${lines.length} selecionados`} onClose={onClose}>
      <PanelNote>
        Total selecionado:{" "}
        <b className={`num ${net < 0 ? "neg" : "pos"}`}>{signedText(net < 0 ? "Expense" : "Income", net)}</b>
      </PanelNote>
      <FormGrid>
        {oneType === "Transfer" ? (
          <>
            <span className={styles.label}>Categoria</span>
            <span className="muted">transferência não tem categoria</span>
          </>
        ) : oneType ? (
          <ComboBox
            label="Categoria"
            options={categories.options(oneType)}
            value={categoryId}
            onChange={setCategoryId}
            placeholder="Manter como está"
          />
        ) : (
          <>
            <span className={styles.label}>Categoria</span>
            <span className="muted">tipos diferentes juntos: escolha um tipo só</span>
          </>
        )}
        <ComboBox
          label="Conta"
          options={accountOptions}
          value={accountId}
          onChange={setAccountId}
          placeholder="Manter como está"
        />
        <DateField
          label="Data"
          value={date}
          onChange={setDate}
          onPendingChange={setDatePending}
          placeholder="Manter como está"
          errorMessage={datePending ? "Data inválida." : undefined}
        />
      </FormGrid>
      {bulk.isError && <InlineError>{errorMessage(bulk.error)}</InlineError>}
      <PanelActions>
        <Button size="sm" variant="primary" onPress={apply} isPending={bulk.isPending} isDisabled={nothingChosen}>
          Aplicar aos {lines.length}
        </Button>
        <ConfirmDelete
          label={`Excluir ${lines.length}`}
          question={`Excluir ${lines.length} lançamentos?`}
          isPending={remove.isPending}
          onConfirm={() => {
            setResult(null);
            remove.mutate(lines, {
              onSuccess: (r) => {
                if (r.failed.length === 0) onClose();
              },
            });
          }}
        />
      </PanelActions>
      {result && (
        <div role="status" className={styles.result}>
          {result.updated} {result.updated === 1 ? "atualizado" : "atualizados"}.
          {result.skippedWithItems > 0 &&
            ` ${result.skippedWithItems} com itens ${result.skippedWithItems === 1 ? "ficou" : "ficaram"} sem a categoria nova (a categoria fica nos itens).`}
          {result.skippedTransfers > 0 &&
            ` ${result.skippedTransfers} ${result.skippedTransfers === 1 ? "transferência ficou" : "transferências ficaram"} sem a conta ou categoria nova (em lote, transferência só muda a data).`}
          {result.skippedInstallments > 0 &&
            ` ${result.skippedInstallments} ${result.skippedInstallments === 1 ? "parcela ficou" : "parcelas ficaram"} como ${result.skippedInstallments === 1 ? "estava" : "estavam"} (parcela só muda pela compra parcelada).`}
          {result.skippedRefunds > 0 &&
            ` ${result.skippedRefunds} ${result.skippedRefunds === 1 ? "estorno ficou como estava" : "estornos ficaram como estavam"} (estorno muda no painel dele).`}
          {result.failed > 0 && ` ${result.failed} não puderam ser salvos.`}
        </div>
      )}
      {remove.data && remove.data.failed.length > 0 && (
        <InlineError>
          {remove.data.deleted} excluídos; {remove.data.failed.length} não puderam ser excluídos.
        </InlineError>
      )}
    </SidePanel>
  );
}
