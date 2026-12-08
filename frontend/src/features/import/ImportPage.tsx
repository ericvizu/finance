import { useMemo, useState } from "react";
import { Link } from "react-router";
import { DropZone, FileTrigger } from "react-aria-components";
import { CircleCheck, Download, FileSpreadsheet, Upload } from "lucide-react";
import { PageHeader } from "../../components/PageHeader/PageHeader";
import { Panel } from "../../components/ui/Panel";
import { Button } from "../../components/ui/Button";
import { Select } from "../../components/ui/Select";
import { Checkbox } from "../../components/ui/Checkbox";
import { InlineError, LoadingState } from "../../components/ui/Feedback";
import { errorMessage } from "../../lib/api/errors";
import { formatDate } from "../../lib/date";
import { formatCents } from "../../lib/money";
import { useAccounts } from "../accounts/accountsApi";
import {
  MAX_ALIASES,
  MAX_ALIAS_LENGTH,
  normalizeAlias,
  useCategories,
  useSaveCategory,
  type Category,
  type CategoryType,
} from "../categories/categoriesApi";
import {
  downloadTemplate,
  normalizeName,
  ROW_ERRORS,
  useImport,
  usePreviewImport,
  type ImportPreview,
  type ImportResult,
  type ImportRow,
  type ImportRowInput,
  type TemplateFormat,
  type UnknownName,
} from "./importApi";
import styles from "./ImportPage.module.css";

const NONE = "none";
const ACCEPTED = [".csv", ".xlsx", "text/csv", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"];

const categoryKey = (type: CategoryType | null, name: string) => `${type}:${normalizeName(name)}`;
const typeLabel = (type: CategoryType | null) => (type === "Income" ? "Receita" : type === "Expense" ? "Despesa" : "—");

// O nome escrito na planilha vira apelido da categoria escolhida, se couber (até 30 letras e 10 apelidos)
function canSaveAlias(name: string, category: Category | undefined) {
  const alias = normalizeAlias(name);
  return (
    !!category &&
    alias.length <= MAX_ALIAS_LENGTH &&
    category.aliases.length < MAX_ALIASES &&
    normalizeName(alias) !== normalizeName(category.name)
  );
}

interface Resolved {
  row: ImportRow;
  accountId: string | null;
  categoryId: string | null;
  status: "ready" | "error" | "pending";
  message: string;
}

// Lançar em lote: baixar o modelo, enviar preenchido, conferir a prévia (escolhendo os nomes que o app não conhece)
// e importar de uma vez
export default function ImportPage() {
  const accounts = useAccounts();
  const expenseCategories = useCategories("Expense");
  const incomeCategories = useCategories("Income");
  const preview = usePreviewImport();
  const runImport = useImport();
  const saveCategory = useSaveCategory();

  const [fileName, setFileName] = useState<string | null>(null);
  const [accountChoice, setAccountChoice] = useState<Record<string, string | null>>({});
  const [categoryChoice, setCategoryChoice] = useState<Record<string, string>>({});
  const [saveAlias, setSaveAlias] = useState<Record<string, boolean>>({});
  const [downloadError, setDownloadError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [result, setResult] = useState<ImportResult | null>(null);

  const allCategories = useMemo(
    () => [...(expenseCategories.data ?? []), ...(incomeCategories.data ?? [])],
    [expenseCategories.data, incomeCategories.data],
  );
  const categoryById = useMemo(() => new Map(allCategories.map((c) => [c.id, c])), [allCategories]);

  const sendFile = (file: File) => {
    setFileName(file.name);
    setResult(null);
    setSaveError(null);
    preview.mutate(file, {
      // Cada nome desconhecido começa com a sugestão da API
      onSuccess: (p: ImportPreview) => {
        setAccountChoice(Object.fromEntries(p.unknownAccounts.map((u) => [normalizeName(u.name), u.suggestionId])));
        setCategoryChoice(
          Object.fromEntries(p.unknownCategories.map((u) => [categoryKey(u.type, u.name), u.suggestionId ?? NONE])),
        );
        setSaveAlias(Object.fromEntries(p.unknownCategories.map((u) => [categoryKey(u.type, u.name), true])));
      },
    });
  };

  const download = (format: TemplateFormat) => {
    setDownloadError(null);
    downloadTemplate(format).catch((e) => setDownloadError(errorMessage(e)));
  };

  const resolved: Resolved[] = useMemo(() => {
    if (!preview.data) return [];
    return preview.data.rows.map((row) => {
      if (row.errors.length > 0) {
        return {
          row,
          accountId: null,
          categoryId: null,
          status: "error",
          message: row.errors.map((e) => ROW_ERRORS[e]).join(" · "),
        };
      }
      const accountId = row.accountId ?? accountChoice[normalizeName(row.accountName)] ?? null;
      const choice =
        row.categoryName && !row.categoryId ? categoryChoice[categoryKey(row.type, row.categoryName)] : null;
      const categoryId = row.categoryId ?? (choice && choice !== NONE ? choice : null);
      const categoryMissing = !!row.categoryName && !row.categoryId && !choice;
      if (!accountId || categoryMissing) {
        return {
          row,
          accountId,
          categoryId,
          status: "pending",
          message: !accountId ? "Escolha a conta" : "Escolha a categoria",
        };
      }
      return { row, accountId, categoryId, status: "ready", message: "Pronto" };
    });
  }, [preview.data, accountChoice, categoryChoice]);

  const ready = resolved.filter((r) => r.status === "ready");
  const errors = resolved.filter((r) => r.status === "error").length;
  const pending = resolved.filter((r) => r.status === "pending").length;
  const total = (type: CategoryType) =>
    ready.filter((r) => r.row.type === type).reduce((sum, r) => sum + (r.row.amount ?? 0), 0);

  const confirm = async () => {
    if (!preview.data) return;
    setSaving(true);
    setSaveError(null);
    try {
      // Primeiro os apelidos marcados, para a próxima planilha já sair certa
      for (const unknown of preview.data.unknownCategories) {
        const key = categoryKey(unknown.type, unknown.name);
        const category = categoryById.get(categoryChoice[key] ?? "");
        if (!saveAlias[key] || !category || !canSaveAlias(unknown.name, category)) continue;
        await saveCategory.mutateAsync({
          id: category.id,
          type: category.type,
          input: {
            name: category.name,
            parentId: category.parentId,
            color: category.color,
            aliases: [...category.aliases, normalizeAlias(unknown.name)],
          },
        });
      }
      const rows: ImportRowInput[] = ready.map((r) => ({
        line: r.row.line,
        type: r.row.type!,
        date: r.row.date!,
        description: r.row.description,
        amount: r.row.amount!,
        accountId: r.accountId!,
        categoryId: r.categoryId,
      }));
      setResult(await runImport.mutateAsync(rows));
      preview.reset();
      setFileName(null);
    } catch (e) {
      setSaveError(errorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  const accountOptions = (accounts.data ?? []).map((a) => ({ value: a.id, label: a.name }));
  const categoryOptions = (type: CategoryType | null) => [
    { value: NONE, label: "Sem categoria" },
    ...allCategories
      .filter((c) => c.type === type)
      .map((c) => {
        const parent = c.parentId ? categoryById.get(c.parentId) : undefined;
        return { value: c.id, label: parent ? `${parent.name} › ${c.name}` : c.name };
      })
      .sort((a, b) => a.label.localeCompare(b.label, "pt-BR")),
  ];

  return (
    <>
      <PageHeader section="Importar" title="Importar lançamentos" />
      <div className={styles.sections}>
        <Panel title="1. Baixe o modelo" subtitle="uma linha por lançamento">
          <div className={styles.body}>
            <p className={styles.text}>
              Colunas: <b>Data</b>, Tipo (Despesa ou Receita; vazio = Despesa), Descrição, <b>Valor</b>, <b>Conta</b> e
              Categoria (o nome ou um apelido). Em negrito, as obrigatórias. O .xlsx já vem com as listas das suas
              contas e categorias e uma aba explicando como preencher.
            </p>
            <div className={styles.buttons}>
              <Button variant="primary" onPress={() => download("xlsx")}>
                <Download size={15} /> Modelo .xlsx
              </Button>
              <Button onPress={() => download("csv")}>
                <Download size={15} /> Modelo .csv
              </Button>
            </div>
            {downloadError && <InlineError>{downloadError}</InlineError>}
          </div>
        </Panel>

        <Panel title="2. Envie o arquivo preenchido" subtitle=".csv ou .xlsx, até 1000 linhas">
          <div className={styles.body}>
            <DropZone
              className={styles.drop}
              getDropOperation={() => "copy"}
              onDrop={async (e) => {
                const item = e.items.find((i) => i.kind === "file");
                if (item && item.kind === "file") sendFile(await item.getFile());
              }}
            >
              <FileSpreadsheet size={22} aria-hidden />
              <span>{fileName ?? "Arraste o arquivo para cá ou"}</span>
              <FileTrigger
                acceptedFileTypes={ACCEPTED}
                onSelect={(files) => {
                  const file = files?.[0];
                  if (file) sendFile(file);
                }}
              >
                <Button>
                  <Upload size={15} /> {fileName ? "Trocar arquivo" : "Escolher arquivo"}
                </Button>
              </FileTrigger>
            </DropZone>
            {preview.isPending && <LoadingState>Lendo o arquivo…</LoadingState>}
            {preview.isError && <InlineError>{errorMessage(preview.error)}</InlineError>}
            {result && (
              <div className={styles.done} role="status">
                <CircleCheck size={16} aria-hidden />
                <span>
                  Importado: {result.expenseCount} {result.expenseCount === 1 ? "despesa" : "despesas"} (
                  {formatCents(result.totalExpense)}) e {result.incomeCount}{" "}
                  {result.incomeCount === 1 ? "receita" : "receitas"} ({formatCents(result.totalIncome)}).{" "}
                  <Link to="/transactions">Ver em Lançamentos</Link>
                </span>
              </div>
            )}
          </div>
        </Panel>

        {preview.data && (preview.data.unknownAccounts.length > 0 || preview.data.unknownCategories.length > 0) && (
          <Panel title="Nomes que o app não conhece" subtitle="escolha a conta ou a categoria certa de cada um">
            <div className={styles.unknowns}>
              {preview.data.unknownAccounts.map((u) => (
                <UnknownLine key={`a:${u.name}`} unknown={u} kind="Conta">
                  <Select
                    aria-label={`Conta para ${u.name}`}
                    options={accountOptions}
                    value={accountChoice[normalizeName(u.name)] ?? null}
                    onChange={(value) => setAccountChoice({ ...accountChoice, [normalizeName(u.name)]: value })}
                    placeholder="Escolha a conta…"
                  />
                </UnknownLine>
              ))}
              {preview.data.unknownCategories.map((u) => {
                const key = categoryKey(u.type, u.name);
                const chosen = categoryById.get(categoryChoice[key] ?? "");
                return (
                  <UnknownLine key={`c:${key}`} unknown={u} kind={`Categoria de ${typeLabel(u.type).toLowerCase()}`}>
                    <Select
                      aria-label={`Categoria para ${u.name}`}
                      options={categoryOptions(u.type)}
                      value={categoryChoice[key] ?? null}
                      onChange={(value) => setCategoryChoice({ ...categoryChoice, [key]: value ?? NONE })}
                    />
                    {canSaveAlias(u.name, chosen) && (
                      <Checkbox
                        isSelected={saveAlias[key] ?? false}
                        onChange={(selected) => setSaveAlias({ ...saveAlias, [key]: selected })}
                      >
                        Guardar “{normalizeAlias(u.name)}” como apelido de {chosen!.name}
                      </Checkbox>
                    )}
                  </UnknownLine>
                );
              })}
            </div>
          </Panel>
        )}

        {preview.data && (
          <Panel
            title="3. Confira e importe"
            subtitle={`${ready.length} ${ready.length === 1 ? "pronto" : "prontos"} · ${errors} com erro · ${pending} esperando um nome`}
            actions={
              <Button variant="primary" isDisabled={ready.length === 0 || saving} onPress={confirm}>
                {saving
                  ? "Importando…"
                  : `Importar ${ready.length} ${ready.length === 1 ? "lançamento" : "lançamentos"}`}
              </Button>
            }
          >
            {preview.data.rows.length === 0 ? (
              <p className={styles.empty}>O arquivo não tem nenhuma linha preenchida.</p>
            ) : (
              <>
                <div className={styles.summary}>
                  <span>
                    Despesas <b className="neg">{formatCents(total("Expense"))}</b>
                  </span>
                  <span>
                    Receitas <b className="pos">{formatCents(total("Income"))}</b>
                  </span>
                  {(errors > 0 || pending > 0) && (
                    <span className={styles.hint}>
                      Só as linhas prontas entram; as outras ficam de fora (corrija no arquivo e envie de novo).
                    </span>
                  )}
                </div>
                {saveError && (
                  <div className={styles.body}>
                    <InlineError>{saveError}</InlineError>
                  </div>
                )}
                <div className={styles.scroll}>
                  <table className={`${styles.table} num`}>
                    <thead>
                      <tr>
                        <th className={styles.r}>Linha</th>
                        <th>Data</th>
                        <th>Tipo</th>
                        <th>Descrição</th>
                        <th className={styles.r}>Valor</th>
                        <th>Conta</th>
                        <th>Categoria</th>
                        <th>Situação</th>
                      </tr>
                    </thead>
                    <tbody>
                      {resolved.map((r) => (
                        <tr key={r.row.line} data-status={r.status}>
                          <td className={`${styles.r} ${styles.faint}`}>{r.row.line}</td>
                          <td>{r.row.date ? formatDate(r.row.date) : "—"}</td>
                          <td>{typeLabel(r.row.type)}</td>
                          <td className={styles.description}>{r.row.description || "—"}</td>
                          <td className={`${styles.r} ${r.row.type === "Income" ? "pos" : ""}`}>
                            {r.row.amount === null ? "—" : formatCents(r.row.amount)}
                          </td>
                          <td>{r.row.accountName || "—"}</td>
                          <td>{r.row.categoryName || <span className={styles.faint}>sem categoria</span>}</td>
                          <td>
                            <span className={styles.status} data-status={r.status}>
                              {r.message}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </Panel>
        )}
      </div>
    </>
  );
}

function UnknownLine({ unknown, kind, children }: { unknown: UnknownName; kind: string; children: React.ReactNode }) {
  return (
    <div className={styles.unknown}>
      <div>
        <span className={styles.unknownName}>“{unknown.name}”</span>
        <span className={styles.unknownMeta}>
          {kind} · {unknown.lines} {unknown.lines === 1 ? "linha" : "linhas"}
          {unknown.suggestionName ? ` · parece ${unknown.suggestionName}` : " · sem sugestão"}
        </span>
      </div>
      <div className={styles.unknownPick}>{children}</div>
    </div>
  );
}
