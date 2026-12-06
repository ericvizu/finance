import { CornerUpLeft } from "lucide-react";
import styles from "./QuickCreateBanner.module.css";

// Aviso no cadastro aberto pelo "Criar …" do lançamento rápido
export function QuickCreateBanner({ name }: { name: string }) {
  return (
    <div className={styles.banner} role="note">
      <CornerUpLeft size={14} aria-hidden className={styles.icon} />
      <span>
        Vindo do lançamento rápido. Ao salvar, você volta para ele com <b>{name.trim() || "o novo cadastro"}</b> já
        escolhido — o que você preencheu lá continua.
      </span>
    </div>
  );
}
