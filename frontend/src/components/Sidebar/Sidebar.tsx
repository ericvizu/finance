import { NavLink } from "react-router";
import {
  ArrowLeftRight,
  BriefcaseBusiness,
  CalendarDays,
  CreditCard,
  House,
  Layers,
  List,
  PiggyBank,
  Upload,
  LogOut,
  Monitor,
  Moon,
  Receipt,
  Repeat,
  Sun,
  Tag,
  Tags,
  Send,
  Zap,
  Users,
  Wallet,
  type LucideIcon,
} from "lucide-react";
import { ACCENTS, useTheme, type ThemePreference } from "../../theme/theme";
import { useAuth } from "../../lib/auth/auth";
import styles from "./Sidebar.module.css";

interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
}

const main: NavItem[] = [
  { to: "/", label: "Início", icon: House },
  { to: "/transactions", label: "Lançamentos", icon: List },
  { to: "/year", label: "Ano", icon: CalendarDays },
  { to: "/invoices", label: "Faturas", icon: CreditCard },
  { to: "/installments", label: "Parcelados", icon: Layers },
  { to: "/goals", label: "Cofrinhos", icon: PiggyBank },
  { to: "/import", label: "Importar", icon: Upload },
];
const registers: NavItem[] = [
  { to: "/accounts", label: "Contas", icon: Wallet },
  { to: "/categories", label: "Categorias", icon: Tag },
  { to: "/tags", label: "Marcadores", icon: Tags },
  { to: "/shortcuts", label: "Atalhos", icon: Zap },
  { to: "/people", label: "Pessoas", icon: Users },
  { to: "/salary", label: "Salário", icon: BriefcaseBusiness },
  { to: "/recurring-incomes", label: "Receitas fixas", icon: Repeat },
  { to: "/recurring-expenses", label: "Despesas fixas", icon: Receipt },
  { to: "/recurring-transfers", label: "Transferências fixas", icon: ArrowLeftRight },
];
const settings: NavItem[] = [{ to: "/telegram", label: "Telegram", icon: Send }];

const themeCycle: Record<ThemePreference, { next: ThemePreference; icon: LucideIcon; label: string }> = {
  system: { next: "light", icon: Monitor, label: "Tema do sistema" },
  light: { next: "dark", icon: Sun, label: "Tema claro" },
  dark: { next: "system", icon: Moon, label: "Tema escuro" },
};

function Item({ to, label, icon: Icon }: NavItem) {
  return (
    <NavLink to={to} end={to === "/"} className={({ isActive }) => `${styles.link} ${isActive ? styles.active : ""}`}>
      <Icon size={16} aria-hidden />
      {label}
    </NavLink>
  );
}

export function Sidebar() {
  const { theme, setTheme, accent, setAccent } = useTheme();
  const ThemeIcon = themeCycle[theme].icon;
  const { user, logout } = useAuth();

  return (
    <aside className={styles.sidebar}>
      <div className={styles.brand}>
        <span className={styles.mark}>F</span>Finance
      </div>

      <nav className={styles.nav} aria-label="Principal">
        {main.map((item) => (
          <Item key={item.to} {...item} />
        ))}
        <div className={styles.secondary}>
          <div className={styles.label}>Cadastros</div>
          {registers.map((item) => (
            <Item key={item.to} {...item} />
          ))}
          <div className={styles.label}>Configurações</div>
          {settings.map((item) => (
            <Item key={item.to} {...item} />
          ))}
        </div>
      </nav>

      <div className={styles.footer}>
        {user && (
          <div className={styles.user}>
            <span className={styles.avatar} aria-hidden>
              {user.name?.trim().charAt(0).toUpperCase()}
            </span>
            <div className={styles.who}>
              <span className={styles.name}>{user.name}</span>
              <span className={styles.email}>{user.email}</span>
            </div>
            <button className={styles.iconButton} onClick={logout} aria-label="Sair" title="Sair">
              <LogOut size={16} />
            </button>
          </div>
        )}
        <div className={styles.prefs}>
          <button
            className={styles.iconButton}
            onClick={() => setTheme(themeCycle[theme].next)}
            title={`${themeCycle[theme].label} — clique para trocar`}
            aria-label={themeCycle[theme].label}
          >
            <ThemeIcon size={16} />
          </button>
          <div className={styles.accents} role="radiogroup" aria-label="Cor de destaque">
            {ACCENTS.map((a) => (
              <button
                key={a.value}
                role="radio"
                aria-checked={accent === a.value}
                aria-label={a.label}
                title={a.label}
                className={styles.swatch}
                data-accent={a.value}
                onClick={() => setAccent(a.value)}
              />
            ))}
          </div>
          <span className={styles.version} title="Versão do app">
            v{__APP_VERSION__}
          </span>
        </div>
      </div>
    </aside>
  );
}
