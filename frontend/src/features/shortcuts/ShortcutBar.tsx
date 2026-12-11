import { Button as AriaButton } from "react-aria-components";
import { Zap } from "lucide-react";
import { formatCents } from "../../lib/money";
import { useShortcuts, type Shortcut } from "./shortcutsApi";
import styles from "./ShortcutBar.module.css";

// Um botão por atalho: o clique preenche o lançamento rápido (quem usa decide o que fazer com ele)
export function ShortcutBar({ onPick }: { onPick: (shortcut: Shortcut) => void }) {
  const shortcuts = useShortcuts();
  if (!shortcuts.data?.length) return null;
  return (
    <div className={styles.bar} role="group" aria-label="Atalhos">
      {shortcuts.data.map((s) => (
        <AriaButton key={s.id} className={styles.shortcut} onPress={() => onPick(s)}>
          <Zap size={11} aria-hidden />
          {s.name}
          <span className={styles.amount}>{s.amount === null ? "R$ ?" : formatCents(s.amount)}</span>
        </AriaButton>
      ))}
    </div>
  );
}
