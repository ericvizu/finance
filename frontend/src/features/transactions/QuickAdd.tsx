import { useRef, useState, type FormEvent, type RefObject } from "react";
import { useLocation, useNavigate } from "react-router";
import { Button as AriaButton, Input, TextField as AriaTextField } from "react-aria-components";
import { ChevronRight, CornerDownLeft, Search } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { ComboBox, type ComboOption } from "../../components/ui/ComboBox";
import { DateField } from "../../components/ui/DateField";
import { InlineError } from "../../components/ui/Feedback";
import { MoneyField } from "../../components/ui/MoneyField";
import { QuantityField } from "../../components/ui/QuantityField";
import { SegmentedControl } from "../../components/ui/SegmentedControl";
import { FormGrid, TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { todayIso } from "../../lib/date";
import type { Account } from "../accounts/accountsApi";
import type { CategoryLookup } from "./categoryLookup";
import { signedText, TYPE_OPTIONS } from "./format";
import { itemsError, newItem, toItemInputs } from "./itemsDraft";
import { ItemsEditor, SplitLink } from "./ItemsEditor";
import { useQuickExample } from "./quickExample";
import { parseQuick } from "./quickParser";
import {
  CONTENT_FIELDS,
  emptyDraft,
  resetQuick,
  setQuick,
  useQuick,
  type DraftField,
  type QuickCreate,
  type QuickDraft,
} from "./quickDraftStore";
import { useSaveTransaction } from "./transactionsApi";
import { useTagLookup } from "../tags/tagLookup";
import { SaveAsShortcut } from "../shortcuts/SaveAsShortcut";
import { ShortcutBar } from "../shortcuts/ShortcutBar";
import type { Shortcut } from "../shortcuts/shortcutsApi";
import styles from "./QuickAdd.module.css";

interface QuickAddProps {
  accounts: Account[];
  accountOptions: ComboOption[];
  categories: CategoryLookup;
  /** Referência do campo de texto (o atalho N põe o foco nele) */
  inputRef: RefObject<HTMLInputElement | null>;
}

// Lançamento rápido: digita "pdq 7 picpay", confere os campos já preenchidos e salva com Enter.
// O que for mexido à mão nos campos fica como está quando o texto muda.
export function QuickAdd({ accounts, accountOptions, categories, inputRef }: QuickAddProps) {
  const { open, text, draft } = useQuick();
  const navigate = useNavigate();
  const location = useLocation();
  const [datePending, setDatePending] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [lastSaved, setLastSaved] = useState<string | null>(null);
  const save = useSaveTransaction();
  const formRef = useRef<HTMLFormElement>(null);

  const category = categories.get(draft.categoryId);
  // Receita não tem itens: eles ficam guardados no rascunho e voltam ao trocar de novo para Despesa
  const items = draft.type === "Expense" ? draft.items : null;
  const accountExists = !draft.accountId || accounts.some((a) => a.id === draft.accountId);
  const parserCategories = categories.all.map((c) => ({ id: c.id, name: c.name, type: c.type, aliases: c.aliases }));
  const tags = useTagLookup();
  const tagId = draft.tagId ?? null;
  const example = useQuickExample(parserCategories, accounts);

  function changeText(next: string) {
    setLastSaved(null);
    const parsed = parseQuick(next, parserCategories, accounts, todayIso(), tags.all);
    const base = emptyDraft();
    setQuick((current) => {
      // Apagou o texto todo: começa de novo, e o próximo texto volta a preencher o que tinha sido mexido à mão
      const restart = !next.trim() && Boolean(current.text.trim());
      const touched = restart ? current.touched.filter((field) => !CONTENT_FIELDS.includes(field)) : current.touched;
      const pick = <K extends DraftField>(field: K, value: QuickDraft[K]): QuickDraft[K] =>
        touched.includes(field) ? current.draft[field] : value;
      const textItems = parsed.items
        ? parsed.items.map((i) => newItem(i.categoryId, i.amount, i.description, i.tagId, i.quantity))
        : null;
      // Divisão feita pelo botão: fica enquanto o texto não traz os itens; quando traz, valem os do texto
      const split = current.split && !restart && !textItems;
      return {
        text: next,
        touched,
        split,
        draft: {
          type: pick("type", parsed.type ?? base.type),
          amount: pick("amount", parsed.amount),
          categoryId: pick("categoryId", parsed.categoryId),
          tagId: pick("tagId", parsed.tagId),
          accountId: pick("accountId", parsed.accountId ?? base.accountId),
          date: pick("date", parsed.date ?? base.date),
          description: pick("description", parsed.description),
          items: pick("items", split ? current.draft.items : textItems),
          quantity: pick("quantity", parsed.quantity),
        },
      };
    });
  }

  // Atalho: preenche tudo, com a data de hoje, e deixa o foco onde falta agir: no valor (atalho sem valor)
  // ou no Salvar (o Enter confirma). O texto livre fica vazio e os campos contam como escolhidos à mão
  function applyShortcut(shortcut: Shortcut) {
    setLastSaved(null);
    setSubmitted(false);
    save.reset();
    const tagName = tags.get(shortcut.tagId)?.name;
    setQuick({
      open: true,
      text: "",
      split: false,
      touched: [...CONTENT_FIELDS, "type", "accountId", "date"],
      draft: {
        ...emptyDraft(),
        type: shortcut.type,
        amount: shortcut.amount,
        accountId: shortcut.accountId,
        categoryId: shortcut.categoryId,
        tagId: shortcut.type === "Expense" ? shortcut.tagId : null,
        description: shortcut.description || tagName || categories.get(shortcut.categoryId)?.name || shortcut.name,
        date: todayIso(),
        items: null,
      },
    });
    // O formulário só existe depois de abrir, e o clique ainda devolve o foco ao botão do atalho: espera um pouco
    setTimeout(() => {
      const form = formRef.current;
      if (!form) return;
      const amountLabel = [...form.querySelectorAll("label")].find((l) => l.textContent?.startsWith("Valor"));
      const amountInput = amountLabel?.htmlFor ? document.getElementById(amountLabel.htmlFor) : null;
      const target = shortcut.amount === null ? amountInput : form.querySelector<HTMLElement>("button[type=submit]");
      target?.focus();
    }, 50);
  }

  const edit =
    <K extends DraftField>(field: K) =>
    (value: QuickDraft[K]) => {
      setLastSaved(null);
      setQuick((current) => {
        const next = { ...current.draft, [field]: value };
        // Trocar o tipo tira a categoria do outro tipo (os itens ficam guardados para a volta a Despesa)
        if (field === "type" && category && category.type !== value) next.categoryId = null;
        // Marcador escolhido sem categoria: vale a categoria padrão dele
        if (field === "tagId" && !next.categoryId) next.categoryId = tags.get(value as string | null)?.defaultCategoryId ?? null;
        return {
          draft: next,
          touched: current.touched.includes(field) ? current.touched : [...current.touched, field],
        };
      });
    };

  // "Criar …" na lista: vai ao cadastro levando o nome; o rascunho fica guardado e volta preenchido
  function createFrom(kind: "account" | "category", name: string) {
    const returnTo = location.pathname + location.search;
    setQuick({ returnTo });
    navigate(kind === "account" ? "/accounts" : "/categories", {
      state: { quickCreate: { name, type: draft.type, returnTo } satisfies QuickCreate },
    });
  }

  const errors = {
    amount: draft.amount ? undefined : "Informe o valor.",
    account: draft.accountId && accountExists ? undefined : "Escolha a conta.",
    date: datePending ? "Data inválida." : draft.date ? undefined : "Informe a data.",
    category: category && category.type !== draft.type ? "Essa categoria é do outro tipo." : undefined,
    items: items ? itemsError(items, draft.amount) : undefined,
  };
  const hasErrors = Object.values(errors).some(Boolean);

  function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (hasErrors || save.isPending) return;
    const input = {
      type: draft.type,
      accountId: draft.accountId!,
      categoryId: items ? null : draft.categoryId,
      tagId: items || draft.type !== "Expense" ? null : tagId,
      quantity: items || draft.type !== "Expense" ? null : (draft.quantity ?? null),
      amount: draft.amount!,
      description: draft.description,
      date: draft.date!,
      items: items ? toItemInputs(items) : undefined,
    };
    save.mutate(
      { input },
      {
        onSuccess: (saved) => {
          setLastSaved(
            `${saved.description || category?.name || "Lançamento"} ${signedText(saved.type, saved.amount)}`,
          );
          resetQuick(saved.accountId);
          setSubmitted(false);
          inputRef.current?.focus();
        },
      },
    );
  }

  return (
    <section className={styles.panel} data-open={open || undefined}>
      <AriaButton className={styles.header} aria-expanded={open} onPress={() => setQuick({ open: !open })}>
        <ChevronRight size={16} className={styles.chevron} aria-hidden />
        Lançamento rápido
        <span className={styles.hint}>
          abrir com <kbd className={styles.kbd}>N</kbd>
        </span>
      </AriaButton>
      <ShortcutBar onPick={applyShortcut} />
      {open && (
        <form ref={formRef} className={styles.body} onSubmit={submit} noValidate>
          <AriaTextField
            aria-label="Lançamento rápido"
            value={text}
            onChange={changeText}
            className={styles.free}
            onKeyDown={(e) => {
              if (e.key === "Escape") setQuick({ open: false });
            }}
          >
            <Search size={16} aria-hidden className={styles.freeIcon} />
            <Input ref={inputRef} className={styles.freeInput} placeholder={example} autoComplete="off" />
          </AriaTextField>
          <p className={styles.group}>
            Confira os campos antes de salvar. Compra mista: o total, “=” e os itens separados por “+”.
          </p>
          <div className={styles.form}>
            <FormGrid>
              <span className={styles.label}>Tipo</span>
              <span className={styles.control}>
                <SegmentedControl aria-label="Tipo" options={TYPE_OPTIONS} value={draft.type} onChange={edit("type")} />
              </span>
              <MoneyField
                label="Valor"
                value={draft.amount}
                onChange={edit("amount")}
                isRequired
                description="Digite só números: 1537 vira 15,37"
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
                  options={categories.options(draft.type)}
                  value={draft.categoryId}
                  onChange={edit("categoryId")}
                  placeholder="Buscar categoria ou grupo…"
                  onCreate={(name) => createFrom("category", name)}
                  errorMessage={submitted ? errors.category : undefined}
                />
              )}
              {draft.type === "Expense" && !items && tags.all.length > 0 && (
                <ComboBox
                  label="Marcador"
                  options={tags.options}
                  value={tagId}
                  onChange={edit("tagId")}
                  placeholder="Opcional (ex.: Coca)"
                />
              )}
              {draft.type === "Expense" && !items && (
                <QuantityField
                  label="Quantidade"
                  value={draft.quantity ?? null}
                  onChange={edit("quantity")}
                  amount={draft.amount}
                />
              )}
              <ComboBox
                label="Conta"
                options={accountOptions}
                value={accountExists ? draft.accountId : null}
                onChange={edit("accountId")}
                placeholder="Buscar conta, cartão ou pessoa…"
                onCreate={(name) => createFrom("account", name)}
                isRequired
                errorMessage={submitted ? errors.account : undefined}
              />
              <DateField
                label="Data"
                value={draft.date}
                onChange={edit("date")}
                onPendingChange={setDatePending}
                isRequired
                errorMessage={submitted ? errors.date : undefined}
              />
              <TextField label="Descrição" value={draft.description} onChange={edit("description")} />
            </FormGrid>
            {items ? (
              <ItemsEditor
                items={items}
                total={draft.amount}
                categoryOptions={categories.options("Expense")}
                tagOptions={tags.options}
                tagDefaultCategory={(id) => tags.get(id)?.defaultCategoryId ?? null}
                onChange={edit("items")}
                // Mudar a forma do lançamento não é editar os itens: o texto continua preenchendo
                onRemoveAll={() =>
                  setQuick((current) => ({
                    draft: { ...current.draft, items: null },
                    touched: current.touched.filter((field) => field !== "items"),
                    split: false,
                  }))
                }
                errorMessage={submitted ? errors.items : undefined}
              />
            ) : (
              draft.type === "Expense" && (
                <div className={styles.split}>
                  <SplitLink
                    hint="ex.: Monster + pdq"
                    onPress={() => {
                      // Começa com a categoria que já estava escolhida. Não conta como mexer à mão: se o texto
                      // ganhar itens depois do "=", eles substituem estes dois
                      setLastSaved(null);
                      setQuick((current) => ({
                        draft: {
                          ...current.draft,
                          items: [
                            newItem(
                              current.draft.categoryId,
                              current.draft.amount,
                              "",
                              current.draft.tagId ?? null,
                              current.draft.quantity ?? null,
                            ),
                            newItem(),
                          ],
                          categoryId: null,
                          tagId: null,
                          quantity: null,
                        },
                        touched: current.touched.filter(
                          (field) =>
                            field !== "items" && field !== "categoryId" && field !== "tagId" && field !== "quantity",
                        ),
                        split: true,
                      }));
                    }}
                  />
                </div>
              )
            )}
          </div>
          {save.isError && <InlineError>{errorMessage(save.error)}</InlineError>}
          <div className={styles.actions}>
            <CornerDownLeft size={14} aria-hidden />
            <span>Enter salva · Tab percorre os campos</span>
            {lastSaved && (
              <span role="status" className={styles.saved}>
                Lançado: {lastSaved}
              </span>
            )}
            <SaveAsShortcut
              input={
                draft.accountId && accountExists && !items
                  ? {
                      type: draft.type,
                      accountId: draft.accountId,
                      categoryId: draft.categoryId,
                      tagId: draft.type === "Expense" ? tagId : null,
                      amount: draft.amount,
                      description: draft.description,
                    }
                  : null
              }
              suggestedName={[
                draft.description || tags.get(tagId)?.name || category?.name,
                accounts.find((a) => a.id === draft.accountId)?.name,
              ]
                .filter(Boolean)
                .join(" ")}
            />
            <span className={styles.spacer} />
            <Button type="submit" size="sm" variant="primary" isPending={save.isPending}>
              Salvar
            </Button>
          </div>
        </form>
      )}
    </section>
  );
}
