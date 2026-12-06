import { useRef, useState } from "react";
import { Button, Input, Tag, TagGroup, TagList, TextField } from "react-aria-components";
import { X } from "lucide-react";
import { FieldHelp, FieldLabel } from "../../components/ui/TextField";
import styles from "../../components/ui/field.module.css";
import local from "./CategoriesPage.module.css";
import { MAX_ALIAS_LENGTH, MAX_ALIASES, normalizeAlias } from "./categoriesApi";

interface AliasesFieldProps {
  value: string[];
  onChange: (aliases: string[]) => void;
}

// Apelidos da categoria em chips: Enter ou vírgula adiciona (colar "a, b" adiciona os dois),
// Backspace no campo vazio tira o último.
// O texto que ficou no campo também entra ao sair dele, para não se perder ao clicar em Salvar.
export function AliasesField({ value, onChange }: AliasesFieldProps) {
  const [draft, setDraft] = useState("");
  const [error, setError] = useState<string>();
  const inputRef = useRef<HTMLInputElement>(null);

  // Adiciona os textos como apelidos (repetidos são ignorados); false se algum não coube
  function addAll(texts: string[]): boolean {
    let next = value;
    let problem: string | undefined;
    for (const text of texts) {
      const alias = normalizeAlias(text);
      if (!alias || next.includes(alias)) continue;
      if (alias.length > MAX_ALIAS_LENGTH) {
        problem = `Cada apelido pode ter até ${MAX_ALIAS_LENGTH} caracteres.`;
        break;
      }
      if (next.length >= MAX_ALIASES) {
        problem = `No máximo ${MAX_ALIASES} apelidos por categoria.`;
        break;
      }
      next = [...next, alias];
    }
    if (next !== value) onChange(next);
    setError(problem);
    return !problem;
  }

  function add() {
    if (addAll([draft])) setDraft("");
  }

  function remove(alias: string) {
    onChange(value.filter((a) => a !== alias));
    setError(undefined);
    // Sem chips a lista some; o foco iria para a página
    if (value.length === 1) inputRef.current?.focus();
  }

  return (
    <TextField
      value={draft}
      onChange={(text) => {
        // Vírgula (digitada ou colada) fecha o apelido; o que vem depois dela continua no campo
        const parts = text.split(",");
        const rest = parts.pop() ?? "";
        if (parts.length === 0) {
          setDraft(text);
          setError(undefined);
        } else {
          setDraft(addAll(parts) ? rest : text);
        }
      }}
      onKeyDown={(e) => {
        if (e.key === "Enter") {
          // Enter aqui adiciona o apelido, não envia o formulário
          e.preventDefault();
          add();
        } else if (e.key === "Backspace" && draft === "" && value.length > 0) {
          remove(value[value.length - 1]);
        } else {
          e.continuePropagation();
        }
      }}
      onBlur={add}
      isInvalid={error ? true : undefined}
      className={styles.field}
    >
      <FieldLabel label="Apelidos" />
      <div className={`${styles.control} ${local.aliasControl}`}>
        {value.length > 0 && (
          <TagGroup aria-label="Apelidos adicionados" onRemove={(keys) => [...keys].forEach((k) => remove(String(k)))}>
            <TagList className={local.aliasList}>
              {value.map((alias) => (
                <Tag key={alias} id={alias} textValue={alias} className={local.aliasChip}>
                  {alias}
                  <Button slot="remove" aria-label={`Tirar ${alias}`} className={local.aliasRemove}>
                    <X size={10} aria-hidden />
                  </Button>
                </Tag>
              ))}
            </TagList>
          </TagGroup>
        )}
        <Input
          ref={inputRef}
          className={`${styles.input} ${local.aliasInput}`}
          placeholder={value.length ? "adicionar…" : "ex.: pdq"}
        />
      </div>
      <FieldHelp description={`Enter ou vírgula adiciona · ${value.length} de ${MAX_ALIASES}`} errorMessage={error} />
    </TextField>
  );
}
