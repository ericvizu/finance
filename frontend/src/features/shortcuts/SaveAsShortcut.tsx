import { useState } from "react";
import { Button as AriaButton } from "react-aria-components";
import { Zap } from "lucide-react";
import { Button } from "../../components/ui/Button";
import { TextField } from "../../components/ui/TextField";
import { errorMessage } from "../../lib/api/errors";
import { MAX_SHORTCUTS, useSaveShortcut, useShortcuts, type ShortcutInput } from "./shortcutsApi";
import styles from "./SaveAsShortcut.module.css";

interface SaveAsShortcutProps {
  /** O que está preenchido no lançamento rápido; null quando não dá para virar atalho (sem conta, compra mista) */
  input: Omit<ShortcutInput, "name"> | null;
  suggestedName: string;
}

// "Salvar como atalho" no lançamento rápido: pede só o nome e guarda o resto como está nos campos
export function SaveAsShortcut({ input, suggestedName }: SaveAsShortcutProps) {
  const [name, setName] = useState<string | null>(null);
  const [created, setCreated] = useState<string | null>(null);
  const shortcuts = useShortcuts();
  const save = useSaveShortcut();
  const full = (shortcuts.data?.length ?? 0) >= MAX_SHORTCUTS;

  if (!input) return null;

  function create() {
    if (!input || !name || name.trim().length < 2) return;
    save.mutate(
      { input: { ...input, name } },
      {
        onSuccess: (saved) => {
          setCreated(saved.name);
          setName(null);
        },
      },
    );
  }

  if (name === null) {
    return (
      <>
        <AriaButton
          className={styles.link}
          isDisabled={full}
          onPress={() => {
            save.reset();
            setCreated(null);
            setName(suggestedName);
          }}
        >
          <Zap size={12} aria-hidden />
          {full ? `Já há ${MAX_SHORTCUTS} atalhos` : "Salvar como atalho"}
        </AriaButton>
        {created && (
          <span role="status" className={styles.created}>
            Atalho “{created}” criado.
          </span>
        )}
      </>
    );
  }

  return (
    <span className={styles.form}>
      <TextField
        aria-label="Nome do atalho"
        value={name}
        onChange={setName}
        maxLength={50}
        autoFocus
        placeholder="Nome do atalho"
        // Enter cria o atalho (e não salva o lançamento); Esc desiste
        onKeyDown={(e) => {
          if (e.key === "Enter") {
            e.preventDefault();
            create();
          } else if (e.key === "Escape") {
            setName(null);
          }
        }}
      />
      <Button size="sm" onPress={create} isPending={save.isPending} isDisabled={name.trim().length < 2}>
        Criar atalho
      </Button>
      <Button size="sm" variant="ghost" onPress={() => setName(null)}>
        Cancelar
      </Button>
      {save.isError && <span className={styles.error}>{errorMessage(save.error)}</span>}
    </span>
  );
}
