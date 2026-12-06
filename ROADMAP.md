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

---

## Depois (sem ordem fixa)

- `refactor/feature-folders` — reorganizar as pastas por funcionalidade **antes** da Fase 2
- **Fase 2:** `feat/category-hierarchy` (ParentId), `feat/transfer`, `feat/credit-card`, `feat/invoice`, `feat/recurring-expense`, `feat/installment`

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
- O resto pode trocar de lugar
