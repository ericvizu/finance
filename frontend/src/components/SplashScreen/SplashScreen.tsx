import styles from "./SplashScreen.module.css";

// Enquanto o app confere se ainda existe sessão (dura uma fração de segundo ao abrir)
export function SplashScreen() {
  return (
    <div className={styles.splash} role="status" aria-label="Carregando">
      <span className={styles.mark} aria-hidden>
        F
      </span>
    </div>
  );
}
