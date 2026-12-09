import { CornerUpLeft } from "lucide-react";
import styles from "./QuickCreateBanner.module.css";

// Aviso no cadastro aberto pelo "Criar …" do lançamento rápido (ou de outro formulário, em origin)
export function QuickCreateBanner({ name, origin = "lançamento rápido" }: { name: string; origin?: string }) {
  return (
    <div className={styles.banner} role="note">
      <CornerUpLeft size={14} aria-hidden className={styles.icon} />
      <span>
        Vindo do formulário de {origin}. Ao salvar, você volta para ele com <b>{name.trim() || "o novo cadastro"}</b> já
        escolhido — o que você preencheu lá continua.
      </span>
    </div>
  );
}
