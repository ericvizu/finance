# Roadmap

Plano de implementação em branches e commits, seguindo o padrão do projeto:

- **Branches:** `feat/<nome>`, `fix/<nome>`, `refactor/<nome>`, `misc/<nome>`
- **Commits:** `tipo: descrição` em inglês, minúsculas, verbo no particípio (`implemented`, `added`, `created`)
- **Entidade nova:** um commit por camada — entidade → DTOs → migration → repository → service → controller → bruno
- **Migrations:** nomes em PascalCase (`AddExpenseEntity`)
- Ao terminar cada branch: merge em `main`

**Antes de tudo:** merge de `feat/expense` em `main`. ✅

---

## Fase 0 — Correções

### 1. `fix/user-authorization`
- [x] `fix: authorize added to user get and update endpoints`
- [x] `fix: user get and update now use id from token (api/user/me)`
- [x] `fix: email normalized to lowercase on register and login`
- [x] `feat: migration NormalizeUserEmails for existing records`

### 2. `fix/secrets`
- [x] `fix: jwt secret and connection string moved to user-secrets`
- [x] `fix: compose credentials moved to .env file`
- [x] `fix: .env.example added and gitignore exception`

> Gerar uma **chave JWT nova**. A antiga continua no histórico do git, então só tirá-la do arquivo não resolve.

### 3. `fix/error-handling`
- [x] `feat: global exception handler with problem details`
- [x] `feat: NotFoundException and ConflictException created`
- [x] `fix: UnauthorizedAccessException mapped to 401`
- [x] `refactor: try/catch removed from salary controller`
- [x] `fix: expense update returns 404 when expense not found`

> Com o handler global, o service pode lançar `NotFoundException` em vez de retornar `null`, o que resolve o 400/404 trocado na Expense.

### 4. `fix/data-consistency`
- [x] `fix: account name uniqueness validated on update`
- [x] `feat: migration AddAccountNameUniqueIndex`
- [x] `fix: AddAsync replaced by Add in repositories`
- [x] `refactor: CreatedAt handled only by database default`
- [x] `fix: value type dto fields made nullable so required validation works`

> Se o banco local já tiver duas contas com o mesmo nome para um usuário, a migration do índice único falha. Limpar esses dados antes.

### 5. `refactor/controllers`
- [x] `refactor: user id extraction moved to base controller`
- [x] `fix: GetAllByAAccount typo`

### 6. `feat/frontend-readiness`
- [x] `feat: cors policy for frontend origin`
- [x] `feat: jwt bearer auth added to swagger ui`
- [x] `refactor: unused Microsoft.AspNetCore.OpenApi package removed`

### 7. `feat/tests`
- [x] `feat: test project created (xunit)`
- [x] `feat: unit tests for account, salary and expense services`

> Testes antes da Fase 1, para cada funcionalidade nova já nascer com teste.

### 8. `misc/readme`
- [x] `misc: readme updated (.net 10, paths, ports)`
- [x] `misc: license file added`

---

## Fase 1 — Modelo revisado

### 9. `misc/class-diagram`
- [x] `misc: class diagram changed (fase 1 revisada)`

> Atualizar o Mermaid e o PNG antes de mexer no código.

### 10. `feat/account-initial-balance`
- [x] `feat: initial balance added to account entity and dtos`
- [x] `feat: migration AddAccountInitialBalance`
- [x] `fix: account delete restricted when it has expenses`
- [x] `feat: migration RestrictAccountDelete`
- [x] `fix: account delete returns 409 when account has transactions`

### 11. `refactor/expense-date`
- [x] `refactor: expense DateSpent renamed to Date`
- [x] `feat: migration RenameExpenseDate`
- [x] `fix: bruno expense requests updated`

> Conferir se a migration gerada usa `RenameColumn`. Se vier `DropColumn` + `AddColumn`, os dados da coluna se perdem.

### 12. `feat/category`
- [x] `feat: category entity and type enum created and added to appdbcontext`
- [x] `feat: category dtos created`
- [x] `feat: migration category`
- [x] `feat: category repository created`
- [x] `feat: category service implemented`
- [x] `feat: category controller implemented`
- [x] `feat: bruno files for category api implemented`

### 13. `feat/expense-category`
- [x] `feat: category id added to expense entity and dtos`
- [x] `feat: migration AddExpenseCategory`
- [x] `fix: expense service validates category ownership and type`
- [x] `fix: bruno expense requests updated`

### 14. `feat/income`
- [x] `feat: income entity created and added to appdbcontext`
- [x] `feat: income dtos created`
- [x] `feat: migration income`
- [x] `feat: income repository created`
- [x] `feat: income service implemented`
- [x] `feat: income controller implemented`
- [x] `feat: bruno files for income api implemented`

> Income já nasce com `Date`, `CategoryId` opcional e `Restrict` na conta, por isso vem depois das branches 10 a 13. A regra de excluir conta (branch 10) passa a verificar receitas também.

### 15. `feat/account-balance`
- [x] `feat: account balance endpoint (initial balance + incomes - expenses)`
- [x] `feat: bruno files for account balance implemented`

### 16. `feat/filters-pagination`
- [x] `feat: date range, account and category filters on expense and income`
- [x] `feat: pagination on list endpoints`
- [x] `fix: bruno requests updated`

---

## Pré-frontend

### 17. `feat/refresh-token`
- [x] `feat: refresh token entity created and added to appdbcontext`
- [x] `feat: migration refresh token`
- [x] `feat: refresh token repository created`
- [x] `feat: login returns access and refresh tokens`
- [x] `feat: refresh endpoint with token rotation`
- [x] `feat: logout endpoint revokes refresh token`
- [x] `feat: cors allows credentials for frontend`
- [x] `feat: bruno files for refresh token implemented`
- [x] `misc: readme and roadmap updated`

> Access token de 15 min no body; refresh token de 7 dias em cookie `httpOnly`, rotacionado a cada uso. Reuso de token antigo revoga todas as sessões do usuário.

### 18. `feat/monthly-summary`
Resumo de um mês — é a coluna "Restante" da planilha e a tela principal do frontend.
- [ ] `feat: monthly summary dtos created`
- [ ] `feat: monthly summary queries added to repositories`
- [ ] `feat: monthly summary service implemented`
- [ ] `feat: summary controller implemented`
- [ ] `feat: bruno files for monthly summary implemented`

> `GET /api/Summary/monthly?year=2026&month=12` → total de receitas, despesas e sobra do mês; totais por conta (as colunas Nubank / Picpay / Extra) e por categoria.

### 19. `feat/yearly-summary`
Visão do ano mês a mês — é a aba de cada ano da planilha (uma linha por mês).
- [ ] `feat: yearly summary dtos created`
- [ ] `feat: yearly summary service implemented`
- [ ] `feat: yearly summary endpoint added to summary controller`
- [ ] `feat: bruno files for yearly summary implemented`

> `GET /api/Summary/yearly?year=2026` → para cada mês: receitas, despesas por conta, total e sobra; totais do ano.

---

## Frontend

A esquematizar — a proposta está em discussão e será detalhada aqui (branches e commits) quando a stack e as telas forem definidas. Vem **antes** da Fase 2: o objetivo é ter um front funcional com o que a API já oferece (+ 18 e 19).

Decidido até agora:
- **Stack:** React + Vite + TypeScript, componentes headless (React Aria) com identidade visual própria — sem tema pronto de biblioteca.
- **Identidade:** base do mockup "C" (menu lateral, faixa de indicadores, painéis) — mockups locais em `frontend/mockups/` (fora do git).
- **Login com Google** (antes da parte de login do frontend): o front recebe o token do Google, a API valida, cria/encontra o usuário no nosso banco e devolve os nossos tokens (access + refresh). O login por e-mail/senha continua (Bruno e testes).

---

## Backlog de ideias

Funcionalidades para o futuro, anotadas durante as conversas (sem ordem definida).

- **Itens do lançamento:** um lançamento continua com o total igual ao do banco (rastreabilidade com o app do Picpay), mas pode ser detalhado em itens com categoria (ex.: 15,00 = Monster 10,00 + pão de queijo 5,00). Os relatórios por categoria usam os itens.
- **Apelidos de categoria e conta:** ex. `pdq` → Pão de queijo, configurados na tela de Categorias; usados pelo lançamento rápido por texto.
- **Lançamento rápido por texto:** "pdq 7 picpay" vira um lançamento pré-preenchido e editável antes de salvar; "repetir um recente" preenche os campos, nunca salva direto.
- **Criar a partir do lançamento rápido:** "Criar 'X'" leva à tela de cadastro com o nome preenchido e volta sem perder o rascunho.
- **Conta do tipo Pessoa (acertos):** o que a pessoa pagou por você soma, o que você pagou por ela abate; o saldo é o valor do pix; registrar o pix como transferência (detalha 30).
- **Foto de cupom / extrato:** ler a imagem e sugerir os lançamentos (e os itens) na caixa de entrada.
- **Histórico de preços:** a partir dos itens (ex.: pão de queijo a 1,75 por unidade ao longo do tempo).
- **Visualizações dos lançamentos:** tabela, por dia e linha do tempo, escolhidas pelo usuário.
- **Tela Ano:** alternar a ordem dos meses (mais recente primeiro).

---

## Fase 2 — Cartão, parcelas e recorrências

Os commits de cada branch serão detalhados ao iniciar a fase (mesmo padrão: um commit por camada + bruno).

### 20. `refactor/feature-folders`
Reorganizar o backend por funcionalidade (`Features/Expense/...`) antes de crescer.

### 21. `feat/transfer`
Mover dinheiro entre contas sem contar como receita/despesa (ex.: guardar no cofrinho, pagar a fatura com a conta corrente). Entra no saldo das contas, mas não nos totais do resumo mensal.

### 22. `feat/credit-card`
Conta do tipo cartão de crédito (Nubank, Picpay): limite e **dia de vencimento** (fixo até o usuário mudar; mudança vale a partir de uma fatura). O fechamento **não é fixo** (o banco varia, ex.: Picpay vence dia 5 e fechou em 29/12): guardar só uma **estimativa** em "dias antes do vencimento" (ex.: 7), usada para prever.

### 23. `feat/invoice`
Faturas por ciclo de fechamento (não pelo mês do calendário): cada fatura tem a **sua** data de fechamento e vencimento — nasce da estimativa e pode ser ajustada para a data real que o banco mostrar; cada compra no cartão cai na fatura aberta; total da fatura (as colunas Nubank / Picpay); fechamento e pagamento da fatura (via transferência).

### 24. `feat/installment`
Compras parceladas ("4 de 6"): uma compra gera as parcelas nas faturas seguintes; lista de parcelados com valor total, parcela atual e quanto falta (a tabela "Parcelado" da planilha).

### 25. `feat/recurring-expense`
Despesas fixas e assinaturas (Spotify, Vivo, Faculdade, Remédio, Psicóloga, Academia, Casa): valor padrão, dia do mês e conta/forma de pagamento; os lançamentos do mês são gerados automaticamente e podem ser ajustados; lista com total mensal (a tabela "Assinatura").

### 26. `feat/recurring-income`
Receitas fixas (ex.: salário líquido todo mês) geradas automaticamente, como as despesas recorrentes.

### 27. `feat/category-hierarchy`
Subcategorias (ex.: Saúde → Remédio, Unimed, Psicóloga), com totais agregados pela categoria pai.

---

## Fase 3 — Demais necessidades da planilha

### 28. `feat/refunds`
Estornos e reembolsos vinculados à despesa original (ex.: "Estorno da Amazon", "reembolso PIX crédito"): abatem do total sem precisar de valor negativo.

### 29. `feat/payslip`
Holerite mensal: salário bruto, descontos (INSS, Vale VT + VR, outros) e adiantamentos (ex.: adiantamento de férias descontado nos meses seguintes); o líquido calculado vira a receita do mês. Evolui o `Salary` atual (hoje só bruto/líquido).

### 30. `feat/contacts`
Pessoas com quem você divide gastos (ex.: Mãe, Vó, amigos): despesas pagas por você para outra pessoa (a receber) ou por outra pessoa para você (a pagar), saldo por pessoa e quitação. Atende os comentários do tipo "Mãe: +remédio −pão" e os reembolsos (Unimed).

### 31. `feat/savings-goals`
Cofrinhos com meta (ex.: Porta, Presentes): alimentados por transferências, com progresso até a meta. Depende de 21.

### 32. `feat/projection`
Projeção dos próximos meses (as abas futuras / "Molde"): salário + recorrências + parcelas futuras → sobra prevista por mês.

### 33. `feat/import`
Importar o histórico da planilha (abas 2024 a 2026) via CSV/XLSX, para não começar do zero.

---

## Necessidades da planilha → onde são atendidas

| Na planilha | Onde |
|---|---|
| Cada compra (somadas nas fórmulas de Nubank / Picpay) | ✅ Despesas com conta, categoria e descrição |
| Coluna "Extra" e comentários do mês | ✅ Despesas com categoria e descrição; pessoas em 30 |
| Receitas "Adicional" (Cartão, Dinheiro) | ✅ Receitas com categoria |
| Salário bruto / líquido | ✅ Salary; descontos e adiantamentos em 29 |
| "Restante" do mês | 18 |
| Aba do ano (linha por mês) | 19 |
| Total da fatura Nubank / Picpay (por ciclo de fechamento) | 22, 23 |
| Tabela "Parcelado" | 24 |
| Tabela "Assinatura" e "Casa" | 25 |
| Salário entrando todo mês | 26 |
| Estornos e reembolsos (valores negativos) | 28 |
| INSS, Vale (VT + VR), adiantamento de férias | 29 |
| "Mãe: +remédio −pão", Unimed | 30 |
| Cofrinho (Porta, Presentes...) | 21, 31 |
| Abas futuras (2027, "Molde") | 32 |
| Histórico 2024–2026 | 33 |

## Extras (fora do plano original)

### `feat/bruno-auto-token`
- [x] `feat: login script saves token to bruno global environment`

### `feat/bruno-tests`
- [x] `feat: bruno requests with automatic ids and tests for collection runner`

### Dentro de `feat/frontend-readiness`
- [x] `fix: microsoft.openapi pinned to patched version (GHSA-v5pm-xwqc-g5wc)`

### `misc/class-diagram-png`
- [x] `misc: class diagram png updated`

## Dependências

- 3 (handler de erros) antes de 4 e 10, que usam `ConflictException`
- 11 e 12 antes de 13 e 14
- 15 depende de 10 e 14
- 18 antes do dashboard do frontend; 19 antes da visão anual do frontend
- 21 antes de 23 (pagamento da fatura) e de 31
- 22 → 23 → 24 (parcelas caem nas faturas)
- 24, 25 e 26 antes de 32
- O resto pode trocar de lugar
