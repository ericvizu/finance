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
- [x] `feat: monthly summary dtos created`
- [x] `feat: monthly summary queries added to repositories`
- [x] `feat: monthly summary service implemented`
- [x] `feat: summary controller implemented`
- [x] `feat: bruno files for monthly summary implemented`

> `GET /api/Summary/monthly?year=2026&month=12` → total de receitas, despesas e sobra do mês; totais por conta (as colunas Nubank / Picpay / Extra) e por categoria.
>
> Executado na fase Frontend (F10). Regras: totais por categoria usam os itens (F8); receitas em conta do tipo Pessoa abatem despesas em vez de contar como receita (F11).
>
> Feito: `totalIncome`, `totalExpense`, `peopleDeduction` e `remaining` (sobra = receitas − despesas). Receita em conta do tipo Pessoa não conta como receita: entra em `peopleDeduction` e abate as despesas, então a regra da F11 já vale aqui. `accounts` traz só as contas com movimento no mês (receita e despesa de cada uma, as que mais gastaram primeiro). `expenseCategories` soma por categoria contando a compra mista pelos itens (dá `totalExpense + peopleDeduction`), com `parentId` para a tela somar o grupo; `categoryId` nulo = sem categoria. `incomeCategories` deixa as contas Pessoa de fora. Agrupado no banco; nenhuma migration.

### 19. `feat/yearly-summary`
Visão do ano mês a mês — é a aba de cada ano da planilha (uma linha por mês).
- [x] `feat: yearly summary dtos created`
- [x] `feat: yearly summary service implemented`
- [x] `feat: yearly summary endpoint added to summary controller`
- [x] `feat: bruno files for yearly summary implemented`

> `GET /api/Summary/yearly?year=2026` → para cada mês: receitas, despesas por conta, total e sobra; totais do ano.
>
> Executado na fase Frontend (F13).
>
> Feito: `months` sempre com os 12 meses (zero quando nada aconteceu), cada um com `income`, `expense`, `peopleDeduction`, `remaining` e as despesas por conta (`accounts`, só as que gastaram). `accounts` no topo são as colunas: contas que gastaram no ano, com o total, a que mais gastou primeiro. Mesmas regras do mensal (receita em conta Pessoa abate as despesas). Usa as consultas do mensal, uma de despesas e uma de receitas por mês; nenhuma migration.

---

## Frontend

Front funcional **antes** da Fase 2. Ordem vai-e-vem: cada branch de backend entra logo antes da tela que precisa dela.

- **Stack:** React + Vite + TypeScript, React Aria Components (headless) com identidade visual própria; TanStack Query, React Router, tipos gerados do Swagger.
- **Identidade:** mockup v6 (`frontend/mockups/app-v6.html`, fora do git) — tokens de cor/tema (4 cores de destaque, claro e escuro).
- **Branches de front:** `feat/front-<nome>`; as de backend seguem o padrão de sempre e estão marcadas com **(backend)**.
- Ajustes de gosto são feitos com o app rodando; estados (carregando, erro, vazio), responsividade e acessibilidade entram por padrão.

### F1. `feat/front-setup`
- [x] `feat: vite react typescript project created`
- [x] `feat: oxlint and prettier configured`
- [x] `feat: design tokens with themes and accent colors added`
- [x] `feat: app shell with sidebar and routes created`
- [x] `feat: api client with types generated from openapi`

> O template atual do Vite já vem com **oxlint** (no lugar do ESLint) e TypeScript 7; o plugin TypeScript do ESLint ainda não suporta TS 7, então ficou oxlint. O `gen:api` roda o `openapi-typescript` via `npx` com TypeScript 5 próprio pelo mesmo motivo.

### F1b. `feat/docker-full-stack`
- [x] `feat: database healthcheck added to compose`
- [x] `feat: migrations applied on api startup when enabled`
- [x] `feat: api service added to compose with secrets from env`
- [x] `feat: frontend dockerfile served by nginx`
- [x] `feat: web service added to compose`
- [x] `misc: readme updated with docker instructions`

> Dois jeitos de rodar: **desenvolvimento** (`docker compose up -d` sobe só banco + Adminer; API e front rodam locais, recarregando sozinhos) e **tudo em um** (`docker compose --profile full up -d --build` sobe também API e front em containers).

### F2. `feat/front-auth`
- [x] `feat: login and register pages implemented`
- [x] `feat: session keeps access token in memory and refreshes on startup`
- [x] `feat: automatic refresh on 401 with a single request in flight`
- [x] `feat: protected routes and logout`

### F3. `feat/account-type` **(backend)**
- [x] `feat: account type enum added to entity and dtos`
- [x] `feat: migration AddAccountType`
- [x] `feat: account list filter by type`
- [x] `fix: bruno account requests updated`

> Tipos: Conta, Cartão de crédito, Dinheiro e **Pessoa** (base das Pessoas mínimas, F11). No JSON: `Bank`, `CreditCard`, `Cash`, `Person`; sem tipo, a conta é criada como `Bank`.

### F4. `feat/category-aliases` **(backend)**
- [x] `feat: category alias entity created and added to appdbcontext`
- [x] `feat: migration category aliases`
- [x] `feat: aliases on category dtos and service`
- [x] `fix: bruno category requests updated`

> Apelidos únicos por usuário (ex.: `pdq` → Pão de queijo), usados pelo lançamento rápido. Guardados em minúsculas, até 10 por categoria (espaços liberados na F4c); no PUT a lista substitui a anterior (sem a lista, mantém).

### F4b. `feat/category-groups` **(backend)**
- [x] `feat: parent category and color added to entity and dtos`
- [x] `feat: migration AddCategoryGroups`
- [x] `feat: one level group rules validated in service`
- [x] `fix: bruno category requests updated`

> Grupos do mockup (ex.: Comida → Mercado, Pão de queijo): a categoria pode ter uma categoria pai do mesmo tipo, com **um nível só**; o grupo tem cor e as subcategorias usam a dele. Categoria com subcategorias não pode ser apagada. Puxado do item 27 da Fase 2, que fica só com os totais agregados pelo grupo.

### F4c. `fix/category-alias-spaces` **(backend)**
- [x] `fix: aliases accept spaces between words`
- [x] `fix: bruno category requests updated`

> Apelidos com mais de uma palavra, como no mockup (`pao de queijo`, `p. queijo`); espaços repetidos viram um só. No lançamento rápido (F9) o apelido precisa aparecer **inteiro e seguido**, e o mais longo vence: `pao de queijo 7 reais` acha Pão de queijo, `pao de 7 reais queijo` não.

### F5. `feat/front-ui-kit`
- [x] `feat: button, input and select components`
- [x] `feat: combobox searching by name, group and alias`
- [x] `feat: date field accepting typed dates with calendar`
- [x] `feat: money field with cents mask`
- [x] `feat: table with selection and side panel layout`

> React Aria Components entrou aqui (com `@internationalized/date` para o calendário). Vitrine das peças em `/ui-kit`, só no modo de desenvolvimento (fica fora do build de produção).

### F6. `feat/front-registers`
- [x] `feat: accounts page implemented`
- [x] `feat: categories page with groups and aliases implemented`
- [x] `feat: salary page implemented`

> Erros da API traduzidos na tela (`lib/api/errors.ts`). Categorias em árvore (grupo → subcategorias), cor só nos grupos, apelidos em chips. No reajuste de salário, o atual pode ser encerrado junto (fim = dia antes do novo início).

### F7. `feat/transactions-list` **(backend)**
- [x] `feat: transaction list dtos created`
- [x] `feat: unified expense and income query with filters and pagination`
- [x] `feat: transaction controller implemented`
- [x] `fix: expense controller returns typed responses`
- [x] `feat: bruno files for transaction list implemented`

> `GET /api/Transaction` → despesas e receitas numa lista só (tipo, conta, categoria, período, paginação). O `ExpenseController` hoje devolve `IActionResult`, então o Swagger não descreve as respostas e os tipos do front saem vazios — trocar por `ActionResult<T>`.

> Feito com UNION ALL no banco (filtros, ordem e paginação valem para as duas listas). Cada linha traz o nome da conta e da categoria. Filtrar por um grupo traz também as subcategorias dele.

### F8. `feat/expense-items` **(backend)**
- [x] `feat: expense item entity created and added to appdbcontext`
- [x] `feat: migration expense items`
- [x] `feat: items on expense dtos with total validation`
- [x] `fix: bruno expense requests updated`

> O lançamento mantém o total igual ao do banco; os itens (categoria + valor) somam exatamente o total. Os totais por categoria passam a usar os itens.

> Feito: `items` opcional no POST/PUT de despesa, de 2 a 20, cada um com categoria de despesa; com itens a despesa fica sem categoria própria. No PUT, sem `items` os itens ficam como estão (e ainda precisam somar o total), `[]` tira todos. Os itens voltam na ordem em que entraram. Filtrar por categoria (em `/api/Expense` e `/api/Transaction`) também acha a despesa por um item dela, e a lista unificada traz `itemCount`. Categoria de item excluída: o item fica, sem categoria. Os totais por categoria ainda não existem; usam os itens quando chegarem (F10).

### F9. `feat/front-transactions`
- [x] `feat: transactions page with filters and pagination`
- [x] `feat: table, by day and timeline views`
- [x] `feat: edit side panel with single and bulk selection`
- [x] `feat: quick add with text parser and editable preview`
- [x] `feat: create account or category from quick add keeping the draft`
- [x] `feat: expense items editor`

> No lançamento rápido, o apelido só vale inteiro e seguido, e o mais longo vence (ver F4c).

> Feito: filtros, página e tamanho ficam na URL (o padrão é o mês atual). Três visualizações (tabela, por dia, linha do tempo); a compra mista abre os itens na tabela. Painel lateral para editar um (trocar o tipo recria como o outro tipo), duplicar com a data de hoje e excluir; em lote, categoria, conta e data (compra com itens fica com a categoria nos itens). Lançamento rápido com N: `pdq 7 picpay ontem` vira a prévia editável, e Enter salva; o que foi mexido à mão não é sobrescrito pelo texto. "Criar …" leva ao cadastro de conta ou categoria e volta com o rascunho guardado. Compra mista direto no texto: `15 comida picpay = 10 monster + 5 pdq` (total antes do "=", itens separados por "+"; sem total vale a soma). Editor de itens no lançamento rápido e no painel, com a soma conferindo o total. Ficaram de fora a busca por descrição e a barra de totais: a API ainda não tem (os totais chegam na F10).

### F10. → item 18 (`feat/monthly-summary`) **(backend)**

> Feito (ver item 18).

### F11. `feat/people-balance` **(backend)**
- [x] `feat: people balance dtos created`
- [x] `feat: people balance service implemented`
- [x] `feat: people balance endpoint added to summary controller`
- [x] `feat: bruno files for people balance implemented`

> **Pessoas mínima:** uma pessoa é uma conta do tipo Pessoa. Despesa na conta dela = ela pagou por você (soma); receita na conta dela = você pagou por ela (abate). Saldo do mês = valor do pix. "Registrar pix" como transferência fica para 21/30.

> Feito: `GET /api/Summary/people?year=2026&month=12` → cada conta do tipo Pessoa (mesmo sem movimento, com zero): `paidForYou` (despesas na conta dela), `youPaid` (receitas), `balance` = `paidForYou − youPaid` (positivo = você manda esse pix; negativo = ela te deve) e as contagens; `total` soma os saldos. Só o mês, sem acumular meses anteriores. Usa as mesmas consultas do resumo mensal; a compra mista conta uma vez por item em `paidForYouCount`.

### F12. `feat/front-month`
- [x] `feat: month page with indicators`
- [x] `feat: by account panel with details`
- [x] `feat: where it went panel with groups and subcategories`
- [x] `feat: people settlements indicator and panel`

> Feito: mês na URL (`/?month=2026-12`, sem ele o mês atual), setas e "Mês atual". Indicadores Entrou, Saiu (com o que foi abatido de pessoas), Sobra com o anel de quanto já saiu, e Acertos com pessoas (a enviar / a receber). À esquerda os 15 lançamentos mais recentes do mês (as três visualizações; clicar abre a tela de Lançamentos com ele no painel de edição); à direita o lançamento rápido (atalho N, igual à tela de Lançamentos), Por conta (cada conta abre nas categorias do mês, compra mista pelos itens; pessoas com o que pagaram e o que você pagou, o total e "Copiar resumo" para o WhatsApp) e Para onde foi (grupos com % e barra, abrindo nas subcategorias, que levam aos lançamentos filtrados). "Registrar pix" fica para 21/30.

### F13. → item 19 (`feat/yearly-summary`) **(backend)**

> Feito (ver item 19).

### F14. `feat/front-year`
- [x] `feat: year page with indicators and chart`
- [x] `feat: month by month table with order toggle`

> Feito: ano na URL (`/year?year=2025`, sem ele o ano atual), setas e "Ano atual". Indicadores Entrou no ano e Saiu no ano (com a média por mês), Sobra no ano ("N de M meses no positivo") e Mês mais caro; médias e meses no positivo contam só os meses que já passaram (12 num ano passado). Gráfico Entrou × saiu por mês com a sobra embaixo de cada mês e o mês em andamento mais claro. Tabela Mês a mês com uma coluna por conta que gastou no ano, a sobra com barra, o mês em andamento destacado, Total e Média no rodapé e a ordem (janeiro primeiro / mais recente primeiro) guardada no navegador; clicar num mês (na tabela ou no gráfico) abre a tela do Mês. "Exportar planilha" ficou de fora (não tem backend).

### F15. `feat/front-people`
- [x] `feat: people page with monthly balance and items`

> Feito: mês na URL (`/people?month=2026-11`, igual à tela do Mês), setas e "Mês atual". Tabela Acertos com cada pessoa: quanto pagou por você, quanto você pagou, o pendente (enviar / receber / acertado) e quantos itens no mês. No painel: criar, renomear e excluir a pessoa (é uma conta do tipo Pessoa; com lançamentos não exclui) e o mês dela linha a linha, com os itens da compra mista, o total a enviar ou a receber, "Copiar resumo" (agora com os itens) e o link para os lançamentos. O mesmo extrato passou a ser usado no Por conta da tela do Mês. Renomear ou excluir conta também atualiza os resumos. Chave pix, "Registrar pix" e acertos anteriores ficam para 21/30 (não têm backend).

### F16. `feat/google-login` **(backend)**
- [x] `feat: google token validation service`
- [x] `feat: google login endpoint creates or finds the user`
- [x] `feat: bruno files for google login implemented`

> O front recebe o token do Google, a API valida e devolve os nossos tokens (access + refresh). Passo manual: criar o "OAuth Client ID" no Google Cloud Console. Login por e-mail/senha continua (Bruno e testes).

> Feito: `POST /api/User/google` com `{ "idToken": "..." }` → mesma resposta do login (access token no corpo, refresh token no cookie). O token é validado com o pacote `Google.Apis.Auth` (assinatura do Google, emissor, validade e audiência = nosso Client ID); só vale e-mail verificado. O usuário é achado pelo e-mail (quem se cadastrou com senha também entra pelo Google) ou criado no primeiro acesso, com o nome do Google e uma senha aleatória (login por senha não funciona para ele). Token inválido → 401; sem `Google:ClientId` configurado → 503 explicando o que falta. Configuração: `Google:ClientId` (user-secrets) ou `GOOGLE_CLIENT_ID` no `.env` do Docker; não é segredo. Nenhuma migration. Falta o passo manual: criar o OAuth Client ID (aplicativo da Web, origens `http://localhost:5173` e `http://localhost:3000`) e configurar o valor.

### F17. `feat/front-google-login`
- [x] `feat: sign in with google button`

> Feito: botão oficial do Google (Google Identity Services) nas telas Entrar e Criar conta, embaixo do formulário, no tema claro ou escuro. O ID token vai para `POST /api/User/google` e a sessão segue igual ao login por senha; erros 401, 503 e API fora do ar com mensagem própria. Sem `VITE_GOOGLE_CLIENT_ID` o botão não aparece. Configuração: `frontend/.env.development.local` (fora do git) no Vite; no Docker o `web` recebe no build o mesmo `GOOGLE_CLIENT_ID` do `.env`. Testado com uma conta Google real em `localhost:3000`: usuário criado no primeiro acesso com o nome do Google.

> **Caixa de entrada:** a tela vem com a Fase 4 (canais de entrada); até lá o item do menu fica oculto.

---

## Backlog de ideias

Funcionalidades para o futuro, anotadas durante as conversas (sem ordem definida).

- **Foto de cupom / extrato:** ler a imagem e sugerir os lançamentos (e os itens) na caixa de entrada.
- **Histórico de preços:** a partir dos itens (ex.: pão de queijo a 1,75 por unidade ao longo do tempo).
- **Canais de entrada (Fase 4):** caixa de entrada de pendentes, tokens pessoais de API, bot de Telegram/Discord, leitor de notificações (Android), lembretes.
- **Bot do Telegram:** conversar com o app pelo Telegram, ligado à conta por um código gerado no app. Lançar mandando uma mensagem (ex.: "mercado 50 nubank", com o mesmo entendimento do lançamento rápido; na dúvida vai para a caixa de entrada), mandar foto do cupom, perguntar "quanto sobrou do mês?" ou "quanto está a fatura do Nubank?" e receber avisos (fatura fechando ou vencendo, despesa fixa lançada, acerto com pessoa pendente). Primeiro canal da Fase 4.
- **Sugestão de cobrir com o cofrinho** (anotada em 20/12/2026, só ideia): o app nunca tira do cofrinho sozinho; quando a Sobra do mês fica negativa (ou uma despesa cai numa conta que é cofrinho), poderia aparecer um botão de sugestão, tipo "Cobrir com a Reserva", que só cria o Tirar se você confirmar. O usuário ainda não achou uma forma útil (menos de 1 mês de uso): rever depois de usar o app por mais tempo, junto com a prévia do cofrinho no card Sobra.

## Correções anotadas

Pedidas durante o uso, para uma rodada de correções no front (sem ordem definida). Branch `fix/front-corrections`:

- [x] `fix: quick entry pending notice clears when empty`
- [x] `fix: mixed purchase items come back when switching to expense`
- [x] `fix: interface texts and tooltips reviewed`
- [x] `misc: roadmap updated`

- **Lançamento rápido pendente:** apagar tudo o que foi digitado ainda deixa o aviso "Lançamento rápido em andamento / Voltar a ele"; sem nada preenchido o aviso tem que sumir.
- **Compra mista ao trocar o tipo:** com "15 picpay = 10 monster + 5 pdq" o detalhamento aparece certo, mas trocar Despesa → Receita → Despesa não mostra os itens de novo até editar o texto; ao voltar para Despesa o detalhamento tem que reaparecer sozinho.
- **Textos da interface:** revisar a escrita de muitas tooltips, dicas e textos do front para ficarem mais claros.

> Feito: o aviso "Lançamento rápido em andamento" só conta o que se perderia (texto, valor, categoria, descrição ou itens; conta, data e tipo já vêm preenchidos) e, quando tudo é apagado, os campos mexidos à mão voltam a ser preenchidos pelo texto. Trocar para Receita não apaga mais os itens da compra mista: eles ficam guardados no rascunho (sem aparecer nem ir para o salvamento) e voltam ao trocar de novo para Despesa, como já fazia o painel de edição. Textos: 38 reescritos em 16 telas (notas dos painéis, dicas dos campos, subtítulos e tooltips), sem jargão nem frase cortada e com os mesmos termos em todo lugar (ex.: "Para selecionar vários lançamentos, use a visualização em tabela", "Alterações valem a partir do próximo mês; excluir não apaga o que já foi lançado"). Testado no navegador (digitar, mexer na descrição e apagar tudo → o aviso some; com texto ele aparece; "15 picpay = 10 monster + 5 pdq" → Receita → Despesa traz de volta 10,00 + 5,00); tsc e lint passam; as imagens Docker do front compilam.

## Ajustes de usabilidade

Pedidos durante o uso, depois da rodada de correções. Branch `fix/usability-adjustments`:

- [x] `fix: app name capitalized`
- [x] `fix: currency symbol on summary values`
- [x] `fix: month page renamed to home`
- [x] `fix: currency symbol sized to fit the summary cards`
- [x] `feat: quick entry example from the user's own entries`
- [x] `fix: quick entry notice hidden on the home page`
- [x] `misc: roadmap updated`

- **Nome do app:** "finance" vira "Finance" no menu e nas telas de entrar e criar conta.
- **R$ nos indicadores:** os valores de destaque têm o "R$": indicadores da Início (Entrou, Saiu, Sobra, Acertos com pessoas) e do Ano, totais de Receitas fixas e Despesas fixas, de Parcelados e de Faturas.
- **Mês → Início:** a tela principal se chama Início no menu e no caminho do topo.
- **Exemplo do lançamento rápido:** o exemplo padrão continua para quem ainda não lançou nada; quem já lançou vê um exemplo com as próprias categorias, apelidos e contas.

> Feito: componente `Currency` com o "R$" menor e mais claro que o número, sem quebrar a linha ("R$ 1.500,00", "+R$ 1.377,80" na sobra), nos indicadores da Início e do Ano e nos totais de Receitas fixas, Despesas fixas, Parcelados e Faturas (tabelas e listas continuam sem o símbolo); o valor dos indicadores encolhe com o card (container query, de 18 a 22 px) para caber em janela estreita. Menu e caminho do topo dizem Início, e a página não encontrada leva para o início. O exemplo do lançamento rápido sai das despesas dos últimos 6 meses (até 50): a categoria mais lançada, escrita pelo menor apelido ou nome, com o valor e a conta da última vez ("mkt 15,90 picpay"), mais uma compra mista: a última de verdade com os itens dela, ou duas categorias da mesma conta ("22,90 picpay = 7 pdq + 15,90 mkt"). Parcelas, estornos e categorias apagadas ficam de fora, e um exemplo só aparece se o próprio lançamento rápido entende o texto de volta com a mesma categoria, conta e valor; sem despesas fica o padrão. O aviso "Lançamento rápido em andamento" também some na Início, que já mostra o lançamento rápido. Testado no navegador (indicadores da Início e do Ano, Despesas fixas, exemplo "mkt 15,90 picpay" com os dados de teste, aviso só fora da Início e de Lançamentos) e com dados simulados (sem despesas, só receitas, uma e duas categorias, conta de duas palavras, compra mista real e ainda carregando, parcela e categoria apagada); tsc e lint passam; a imagem Docker do front compila.

## Correções anotadas (2ª rodada)

Pedidas durante o uso, depois dos ajustes de usabilidade (sem ordem definida; vêm mais).

- **Categorias, criar seguido:** depois de salvar uma subcategoria nova, o formulário tem que voltar limpo para a próxima (mantendo o mesmo grupo escolhido). Hoje ele continua com a que acabou de ser criada: preencher outro nome e salvar sobrescreve a anterior em vez de criar outra. O mesmo para grupo.
- **Categorias, "+" no grupo:** um botão "+" ao lado de cada grupo cadastrado na lista, para criar uma subcategoria dele direto, sem passar por "Nova subcategoria".
- **Despesa fixa, dia do mês:** dá para criar sem escolher o dia do mês, mas, depois de criada, a edição não deixa tirar o dia. Decidir: ou o dia é opcional e a edição permite limpar, ou é obrigatório e falta o "*" (e a validação ao criar).
- **Sugestão de categoria pela descrição:** ao digitar a descrição, sugerir a categoria cujo nome, subcategoria ou apelido bate (ex.: despesa fixa "Spotify" → categoria Streaming, que tem o apelido "spotify"), em vez de ter que buscar de novo no campo Categoria. Valer em todos os lugares onde se lança: despesas fixas, receitas fixas, parcelados, lançamentos.
- **Preenchimento parcial conservado:** formulários de parcelado, receitas e despesas (fixas e lançamentos) têm que guardar o que já foi preenchido. Ex.: começar a preencher, ver que a categoria não existe, ir em Categorias (ou usar um "+" ali mesmo para criar a categoria), cadastrar e voltar sem perder os dados, como o lançamento rápido já faz.
- **Parcelamento, número de parcelas:** a lista vai até 12x, com uma opção "Outro" para digitar um número inteiro (até 72), e o valor da parcela é calculado do mesmo jeito; em vez da lista com as 72 opções.
- **Exemplo do lançamento rápido sem despesas fixas:** o exemplo montado com os lançamentos da pessoa não pode usar uma categoria ou subcategoria que tem uma despesa fixa em vigência (ex.: hoje sugere "aluguel mãe" e "celular", que já entram sozinhos pela despesa fixa e ninguém lança à mão). Vale para a parte comum e para a compra mista do exemplo.
- **Menu lateral, espaçamento:** mais distância entre o grupo principal (Início, Lançamentos, Ano…) e o título "Cadastros", e os itens mais próximos entre si na vertical.
- **Lançamentos, intervalo da fatura:** a barra de intervalo de datas da tela Lançamentos ganha a opção de usar o período da fatura de um cartão, do fechamento anterior até a véspera do próximo (ex.: Picpay de 27/11 a 28/12). Assim ficam juntos os lançamentos de novembro que ainda contam na fatura atual. O período sai das datas que cada fatura já guarda (Faturas, item 23).
- **Parcelamento no cartão segue a fatura:** hoje cada parcela cai no mesmo dia do mês seguinte, e isso pode pôr duas parcelas na mesma fatura. Ex.: o Picpay fatura de 27/11 a 28/12 (fecha 29/12); uma compra de 28/11 em parcelas põe 28/11 e 28/12 na mesma fatura. No cartão com vencimento e fechamento cadastrados, a 1ª parcela fica na data da compra e cada uma das seguintes vai para o 1º dia do período da fatura seguinte (o dia do fechamento), uma parcela por fatura. Usar as datas reais das faturas que já existem e as estimadas do cartão para as futuras. Em conta que não é cartão continua uma por mês no mesmo dia. Decidir junto: refazer as parcelas das compras já lançadas (como a de 28/11) ou valer só para as novas e para quando a compra for salva de novo.
- **Início pelo mês da fatura no cartão:** na Início, as despesas de cartão contam no mês da fatura e não no mês do calendário. Ex.: Picpay de 27/11 a 28/12 é o "mês" de dezembro inteiro, inclusive a compra de 28/11. Do jeito que está, os totais não batem com a planilha, mesmo com tudo lançado certo. Contas que não são cartão continuam pelo mês do calendário. Afeta o resumo do mês (Entrou, Saiu, Sobra, Por conta, Para onde foi) e precisa decidir o mesmo para Ano, Próximos meses e Pessoas. Decidido: o mês da fatura é o mês em que cai a maior parte do período, para todos os cartões (Picpay de 26/11 a 28/12 e Nubank de 05/12 a 04/01 ficam os dois em dezembro); na prática, fecha a partir do dia 15 → mês do fechamento, antes disso → mês anterior. Conferido com a planilha de dezembro: com esta regra, a parcela por fatura e o salário lançado, a Sobra bate com o "Restante" (11,33), sobrando só os 0,11 da 1ª parcela da placa.
- **Despesa fixa, fim com ano:** para pôr o fim em 07/2027 (fim da faculdade) não fica claro como escolher o ano. Hoje "Termina em" mostra só os meses, e o campo Ano do fim aparece só depois de escolher um mês (e lista só até dois anos à frente). O fim tem que mostrar mês e ano juntos desde o começo, ou virar um campo só de mês/ano, com anos suficientes para frente. Fazer o mesmo em Receitas fixas e no início das duas.
- **Categoria só da lista:** nos campos de categoria (e de conta) não pode dar para salvar com um texto digitado que não foi escolhido da lista nem criado pelo "Adicionar". Ex.: escrever um nome qualquer em Categoria e salvar o lançamento não pode gerar um lançamento com categoria quebrada. O texto solto tem que dar erro no campo (ou ser limpo) até escolher uma opção.
- **Parcelado, valor da parcela:** o cartão cobra todas as parcelas iguais e o total pago pode ficar abaixo do preço (ex.: placa de 6.299,99 em 12x de 524,99 = 6.299,88, um "desconto" de 0,11). Hoje o app põe os centavos que sobram na 1ª parcela (525,10 + 11 × 524,99). Deixar informar o valor da parcela (o total vira parcela × quantidade) ou arredondar para baixo com todas iguais, em vez de jogar a sobra na 1ª.
- **Salário entrando sozinho:** para o salário aparecer em "Entrou" hoje é preciso criar à parte uma receita fixa do tipo Salário, o que não é intuitivo: ter o salário cadastrado já deveria lançar o líquido todo mês (ou o cadastro do salário oferecer isso na hora), no começo do mês.
- **Limpar cada filtro:** os campos de filtro (Conta, Categoria, datas, Tipo) não têm como limpar um só; hoje é apagar o texto à mão ou "Limpar filtros" para todos. Pôr um "×" nos campos opcionais. Como os filtros usam os mesmos componentes de campo (ComboBox, DateField, Select) do resto do app, o "×" entra no componente e vale em todo lugar onde o campo é opcional.
- **Início com o que importa primeiro:** a Início tem que mostrar logo o que se olha na planilha, nesta ordem: quanto sobra ou falta no mês (o "Restante"), o valor da fatura do mês de cada cartão (ex.: Picpay) e, no começo do mês seguinte, quanto mandar de pix para a Mãe (o acerto, que antes era calculado à mão).
- **Fechamento do cartão em dias úteis:** hoje o cartão guarda "fecha N dias antes" do vencimento em dias corridos, mas o Picpay costuma fechar 4 dias úteis antes do vencimento (vencimento 05/10 → fechou 29/09; 05/11 → 29/10, pulando Finados; 05/01 → 29/12, pulando o Ano-Novo). Em dias corridos isso varia (6 com fim de semana no meio, 7 com feriado, 4 quando vence na sexta), então nenhum número fixo acerta todos os meses. Dar no cadastro do cartão a opção de contar o fechamento em dias úteis (pulando sábados, domingos e feriados nacionais) para estimar as faturas futuras. As datas reais continuam podendo ser corrigidas em Faturas, para os meses que fogem da regra (ex.: vencimento 05/12, num sábado, fechou 26/11).

### Bloco A — valores batendo com a planilha (`fix/invoice-month`)
Os itens acima que mudam os números da Início: mês da fatura, parcela por fatura, parcelas iguais, salário entrando sozinho, intervalo da fatura em Lançamentos e a Início com o que importa primeiro.
- [x] `feat: invoice month rule implemented`
- [x] `fix: card installments follow the invoice`
- [x] `fix: installments split in equal amounts`
- [x] `feat: monthly summary by invoice month`
- [x] `feat: yearly summary and projection by invoice month`
- [x] `feat: transactions filter by invoice period`
- [x] `feat: salary income generated from the salary`
- [x] `feat: home page shows remaining, invoices and pix first`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito: `InvoiceMonths` monta os períodos de fatura de cada cartão com vencimento e fechamento (as faturas já criadas, cada uma do fechamento anterior até a véspera do seu, e as estimadas antes e depois delas) e dá o "mês" de cada uma: o mês com mais dias do período (empate fica com o seguinte). `InvoicePeriodService`/`InvoiceCalendar` carregam os cartões e as faturas uma vez e respondem o `MonthScope` do mês (mês do calendário + o período da fatura do mês de cada cartão), aplicado no banco por `MonthScopeQuery.InScope` nas consultas de despesas, receitas e estornos do resumo. Resumo do mês e do ano contam o cartão pela fatura do mês (`accounts[].periodFrom/periodTo` na resposta; o painel Por conta mostra "fatura 26/11 a 28/12" e abre os lançamentos da fatura); Pessoas segue pelo mês do calendário (pessoa não é cartão). Próximos meses: a despesa fixa no cartão conta no mês da fatura da sua data (dia 29 no Picpay é a fatura do mês seguinte). Parcelado no cartão com vencimento: a 1ª parcela na data da compra e cada uma das seguintes no 1º dia da fatura seguinte (o fechamento), uma por fatura; nas outras contas continua uma por mês. Parcelas todas iguais, arredondadas para baixo, e o total salvo é parcela × quantidade (6.299,99 em 12x = 12 × 524,99 = 6.299,88); as compras já lançadas não mudam sozinhas, só ao salvar de novo. Lançamentos: campo "Fatura" nos filtros (as 6 últimas de cada cartão, "Picpay · dez/2026 (26/11 a 28/12)") que preenche o período e o cartão. Salário: o cadastro ganhou "Dia do pagamento", "Recebe em" e categoria; com dia e conta ele mantém sozinho a receita fixa ligada (que gera o holerite e a receita do líquido no dia), começando no mês atual (ou no início do salário, se for depois) para não gerar meses passados de uma vez; salvar já gera o mês. Salário que já tinha a receita fixa aparece com ela preenchida. Início: Restante (ou Negativo) primeiro, depois um cartão "Fatura <cartão>" por cartão com o período, um "Pix para <pessoa>" por pessoa com pendência (com o que veio de antes e a chave pix) e só depois Entrou e Saiu. Bruno: parcelas iguais, parcelas por fatura, salário com recebimento (e só com o dia: 400), resumo pelo mês da fatura; dois requests antigos tinham o filtro só em `params:query` e não na URL (passavam por acaso) e foram corrigidos. Testado: 385 testes unitários, Bruno completo na dev API (226 requests, 455 testes), nenhuma mudança no modelo do EF, navegador na dev (filtro da fatura, salário gerando o holerite e a receita de 05/12, Início com fatura e pix), imagens Docker compilam. Conferido no banco real (só leitura): com o fechamento da fatura de novembro do Picpay em 26/11 e a placa salva de novo, dezembro fica Entrou 1.897,03, Saiu 1.885,70, Restante 11,33, igual à planilha.

### Ajustes da Início (`fix/home-adjustments`)
Pedidos depois do bloco A: os cartões de cima da Início voltam a ser os de antes (o pedido de "ver a fatura do Picpay" já fica atendido pelo painel Por conta, que mostra o período da fatura), filtros na lista da Início, a soma do que está filtrado em Lançamentos e o aviso do lançamento rápido esquecido cobrindo as outras telas.
- [x] `fix: home page stats restored`
- [x] `feat: account and category filters on the home transactions`
- [x] `feat: transactions total endpoint`
- [x] `feat: transactions page shows the total of the filters`
- [x] `fix: quick entry notice can be discarded`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito: a Início voltou a Entrou, Saiu, Sobra e Acertos com pessoas (revert do commit dos cartões de fatura e pix); o resumo pelo mês da fatura e o "fatura 26/11 a 28/12" do Por conta continuam. A lista de lançamentos da Início ganhou Conta e Categoria (um grupo traz as subcategorias), e "Ver todos" leva os filtros. `GET /api/Transaction/total` com os mesmos filtros da lista soma tudo o que eles trazem, em todas as páginas: receitas somam, despesas subtraem e transferência só conta com uma conta no filtro (entrando soma, saindo subtrai); volta `income`, `expense`, `transfersIn`, `transfersOut`, `total` e `count`. Em Lançamentos o título mostra "5 lançamentos · soma +R$ 4.577,80" (ex.: Conta = Mãe → −482,64). O aviso "Lançamento rápido em andamento" ganhou um "×" que descarta o rascunho. Testado: 387 testes unitários, Bruno completo na dev API (228 requests, 460 testes) e no navegador (filtro Picpay na Início com 5 lançamentos, "Ver todos" com a soma +4.577,80, o "×" do aviso na tela Faturas).

### Bloco B — erros que deixam dado errado (`fix/form-entries`)
Categoria só da lista, categorias criadas em sequência, dia da despesa fixa (decidido: obrigatório) e mês e ano juntos no início e no fim das fixas.
- [x] `fix: combo box accepts only listed options`
- [x] `fix: categories form resets after creating`
- [x] `fix: recurring expense day of month required`
- [x] `feat: month and year picker for recurring start and end`
- [x] `misc: roadmap updated`

> Feito: o `ComboBox` (categoria, conta e os outros campos de lista) já voltava para a opção escolhida ao sair do campo com um texto que não leva a nenhuma opção, mas o Enter com esse texto seguia para o formulário e salvava sem categoria. Agora o Enter fica no campo, e nos dois casos o campo avisa "“zzz” não está na lista: escolha uma opção (ou crie pelo “Criar”)" até mexer de novo. Categorias: criar um grupo ou uma subcategoria deixa o formulário limpo para a próxima, no mesmo grupo, com o aviso "“Seq A” criada. Preencha a próxima"; antes ele virava a edição da recém-criada, e salvar de novo a sobrescrevia. Despesa fixa: o dia do mês começa vazio na criação, com "*" e "Escolha o dia do mês." (a API já exigia; antes o formulário sugeria o dia de hoje sem a pessoa perceber). Novo campo `MonthField` (mês e ano num campo só): digitar 07/2027 ou 072027, ou escolher numa grade de meses com as setas do ano, sem limite de anos; o fim opcional tem o botão "Sem fim". Substitui os quatro selects de mês e ano no início e no fim das despesas e receitas fixas. Testado no navegador na dev: Enter com "zzzqq" na categoria do lançamento rápido não salva e mostra o aviso; "Seq A" e "Seq B" criadas em sequência no mesmo grupo; a despesa fixa sem dia mostra o erro; "Faculdade teste" criada no dia 10, de 03/2027 (pela grade) a 07/2027 (digitado).

### Bloco C — lançar mais rápido (`feat/faster-entry`)
"×" nos campos opcionais, categoria sugerida pela descrição, preenchimento parcial conservado (com o "Criar" da categoria ali mesmo), "+" no grupo, parcelas até 12x com "Outro" e o exemplo do lançamento rápido sem despesas fixas.
- [x] `feat: clear button on optional fields`
- [x] `feat: category suggested from the description`
- [x] `feat: forms keep what was filled in`
- [x] `feat: add subcategory from the group`
- [x] `feat: installments count up to 12 with other`
- [x] `fix: quick entry example skips recurring categories`
- [x] `misc: roadmap updated`

> Feito: `FieldClear` ("×", botão nativo fora da ordem do Tab, porque um Button do React Aria dentro de Select/ComboBox vira o gatilho da lista pelo contexto) entra no `ComboBox`, `DateField` e `MonthField` quando o campo não é obrigatório (`isClearable` muda o padrão) e no `Select` só quando pedido (muitos sempre têm valor); no Select, Delete ou Backspace também limpam. Nos filtros de Lançamentos: Conta, Categoria e Tipo (quando não é "Tudo") têm o "×"; De e Até não, porque o período sempre tem começo e fim. Sugestão de categoria (`suggestOption` + `useCategorySuggestion`): o nome ou apelido que aparece como palavra inteira na descrição (o trecho mais longo; com 3 letras ou mais) preenche a Categoria enquanto ela está vazia ou ainda é a sugerida, com "Sugerida pela descrição"; uma escolhida à mão nunca é trocada. Vale no lançamento (painel), parcelado e despesas e receitas fixas; o lançamento rápido já tinha o dele. Rascunho (`lib/formDraft.ts`, sessionStorage): a criação de parcelado, despesa fixa e receita fixa guarda o que foi preenchido e volta com ele (some ao salvar ou fechar o painel); o "Criar “nome”" da Categoria nesses formulários abre o cadastro de categorias com o aviso "Vindo do formulário de despesa fixa", e salvar (ou cancelar) volta para a mesma tela, que reabre o formulário com a categoria nova escolhida. Categorias: "+" em cada grupo abre a nova subcategoria já nele. Parcelado: a lista vai até 12x, e "Outro…" mostra o campo "Quantas" (2 a 72), com "24x de 41,66 (total pago 999,84)". Exemplo do lançamento rápido: categorias com despesa fixa em vigência no mês ficam de fora, na parte comum e na compra mista. Testado no navegador na dev: "×" de Conta e Tipo nos filtros; "Feira mkt1796597210 semanal" → Mercado editado 1796597210; despesa fixa "Academia nova" → "Criar “Musculacao”" → salvar → de volta com a descrição e a categoria; "+" em Comida 1796608102; 24x de 1.000,00; com uma despesa fixa em Mercado, o exemplo deixou de usar "mkt 15,90 picpay".

### Bloco D — visual (`fix/sidebar-spacing`)
- [x] `fix: sidebar spacing adjusted`
- [x] `misc: roadmap updated`

> Feito: no menu lateral, os itens ficaram mais próximos (5px em cima e embaixo em vez de 7px, 1px entre eles) e o título "Cadastros" ganhou 18px de distância do grupo principal (Início, Lançamentos, Ano…). Conferido no navegador.

### Bloco E — cartão (`feat/business-day-closing`)
Fechamento do cartão em dias úteis.
- [x] `feat: business days calendar`
- [x] `feat: card closing in business days`
- [x] `feat: business days option on the card form`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito: `BusinessDays` sabe os dias úteis dos bancos: sem sábados, domingos e os feriados bancários nacionais (1/1, 21/4, 1/5, 7/9, 12/10, 2/11, 15/11, 20/11, 25/12 e os que andam com a Páscoa: segunda e terça de Carnaval, Sexta-feira Santa e Corpus Christi). `Subtract` conta N dias úteis para trás (4 antes de terça 05/01/2027 = 29/12/2026). O cartão ganhou `ClosingInBusinessDays` (migration `AddCreditCardClosingInBusinessDays`, falso nos que já existem) e `closingInBusinessDays` em `api/CreditCard` (opcional; sem ele, dias corridos). A regra (`ClosingRule`: quantos dias e se são úteis) passa por todas as estimativas de fatura: a fatura aberta, as faturas geradas, os períodos do mês da fatura e as datas das parcelas. As datas reais em Faturas continuam valendo. Contas: no cartão, "Contados em" Dias corridos ou Dias úteis, ao lado do Fechamento. Com 4 dias úteis e vencimento no dia 5, setembro, outubro e dezembro de 2026 batem com os fechamentos reais do Picpay (29/09, 29/10, 29/12); novembro (vencimento num sábado, fechou 26/11) continua precisando da data real em Faturas. Testado: 407 testes unitários, Bruno completo na dev API (229 requests, 464 testes), nenhuma mudança pendente no modelo do EF, navegador na dev (cartão com 4 dias úteis → fatura aberta fecha 29/12, que em dias corridos seria 01/01).


## Correções anotadas (3ª rodada)

Pedidas durante o uso, depois da 2ª rodada (sem ordem definida; vêm mais).

- **Lançamentos, busca pela descrição:** um campo de texto nos filtros da tela Lançamentos que acha os lançamentos cuja descrição (ou a descrição de um item da compra mista) contém o que foi digitado, sem diferenciar maiúsculas e acentos, com a soma do resultado como nos outros filtros. Serve para acompanhar um item sem criar uma subcategoria para ele (ex.: "coca" acha as Cocas de Comida › Bebidas, do mercado e do delivery). As categorias ficam em dois níveis, no nível do orçamento, e o item específico vai na descrição.


### Lançamento rápido e versão 1.0.0 (`fix/quick-entry-items`)
Os itens da compra mista paravam de seguir o texto, e o app ganhou versão e um jeito seguro de voltar a ela.
- [x] `fix: quick entry items follow the text`
- [x] `feat: items inherit the entry category`
- [x] `feat: app version 1.0.0`
- [x] `feat: versioned release and rollback`
- [x] `misc: roadmap updated`

> Feito: "Detalhar em itens" contava como mexer nos itens à mão, então o que vinha depois do "=" não chegava mais neles (ficava 19,98 + um item vazio), e o rascunho ficava travado até salvar, mesmo apagando o texto. Agora "Detalhar" e "Remover detalhamento" mudam só a forma do lançamento: a divisão do botão fica enquanto o texto não tem itens, e os itens escritos depois do "=" tomam o lugar dela. Apagar o texto todo também libera o que tinha sido mexido à mão. Item sem categoria herda a categoria escrita antes do "=" (`10 bebidas picpay = 5 coca + 5 monster` → dois itens em Bebidas, com as descrições "coca" e "monster"). Versão 1.0.0 no `package.json` e no `Finance.csproj`, mostrada no rodapé do menu. Release = tag `v1.0.0` + backup com a versão no nome (`backup-db.ps1 -Label v1.0.0`) + imagens Docker `finance-api:1.0.0` e `finance-web:1.0.0` (`FINANCE_VERSION` no `compose.yaml`); o README explica como voltar (restaurar o backup e subir as imagens da versão, sem compilar). Testado: 407 testes unitários, Bruno completo na dev API (229 requests, 464 testes), build de produção, navegador na dev (o caso do print, um rascunho já travado destravando ao apagar o texto, herança da categoria, lançamento salvo com os itens "coca" e "monster", "v1.0.0" no menu).


## Versão 1.1 — busca e marcadores

Combinado em 09/12/2026, depois da v1.0.0. A partir daqui cada branch entra na main com `git merge --no-ff` (um commit de merge por funcionalidade). Decisões:
- **Categoria de um item com marcador:** vale a categoria escrita no próprio item, senão a categoria padrão do marcador, senão a categoria antes do "=" (`15 comida picpay = 10 monster + 5 pdq` → o Monster em Bebidas; uma Coca no delivery é `5 coca delivery`).
- **Um marcador por lançamento ou item** (sem vários). "Vícios" = filtrar por Coca e Monster juntos.
- **Conversão no banco real:** Coca-Cola e Energético viram os marcadores Coca e Monster (padrão: nova Comida › Bebidas); Pão de queijo vira o marcador Pão de queijo (padrão: nova Comida › Lanches).
- **Ordem:** a busca primeiro, depois os marcadores. A tag `v1.1.0` só sai depois que o usuário avaliar no uso.

### `feat/description-search`
A busca pela descrição da 3ª rodada.
- [x] `feat: transactions search by description`
- [x] `feat: search field on the transactions filters`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito: `search` em `api/Transaction` e `api/Transaction/total`: procura o texto na descrição do lançamento e na de cada item, sem diferenciar maiúsculas e acentos (extensão `unaccent` do Postgres, migration `AddUnaccentExtension`); `%` e `_` digitados valem como letras. Numa compra mista achada por um item, a soma conta só os itens achados (Mercado 15,00 = Coca 5,00 + Pão de queijo 10,00: "coca" soma 5,00); achada pela descrição da compra, conta a compra inteira. Lançamentos: campo "Busca" nos filtros (na URL como `q`), que filtra depois de uma pausa na digitação, com "×" para limpar; "Limpar filtros" também limpa a busca. Testado: testes unitários do padrão da busca, Bruno completo na dev API (231 requests, 472 testes), navegador na dev ("COCA" acha a compra mista e soma 5,00).

### `feat/tags`
Marcadores: o que é a compra (Coca, Monster), além da categoria (para onde vai o dinheiro).
- [x] `feat: tag entity`
- [x] `feat: tag crud`
- [x] `feat: tags on expenses and items`
- [x] `feat: convert subcategory into tag` (entrou junto no `feat: tag crud`: a conversão usa o mesmo repositório e serviço)
- [x] `feat: tags page`
- [x] `feat: tag field on transactions and items`
- [x] `feat: quick entry recognizes tags`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito: marcadores (`api/Tag`): nome, apelidos e categoria padrão opcional; nome e apelidos não podem repetir os de outro marcador nem os de uma categoria (e vice-versa), para o lançamento rápido saber o que foi digitado. `api/Tag/totals?from&to` soma o gasto de cada marcador no período (despesas com ele + itens com ele). `POST api/Tag/from-category/{id}` transforma uma subcategoria de despesa em marcador: os lançamentos dela vão para a categoria de destino com o marcador, os apelidos passam para ele, despesas fixas e parcelados vão para o destino, e a subcategoria é excluída (tudo numa transação). Despesas e itens ganharam `tagId` (uma despesa com itens não tem marcador próprio, cada item tem o seu); a lista de lançamentos traz `tagId`/`tagName` e filtra por `tagIds` (vários juntos), e numa compra mista a soma conta só os itens com esses marcadores, combinando com a busca. Excluir um marcador deixa os lançamentos, sem ele. Tela: Cadastros › Marcadores (gasto do mês em cada um), "Virar marcador…" no painel de uma subcategoria de despesa, campo Marcador no painel do lançamento, em cada item e no lançamento rápido (escolher um sem categoria põe a padrão dele), selo do marcador na lista e filtro "Marcadores" com chips (URL `tags=a,b`). Lançamento rápido: `5 coca` → marcador Coca na categoria padrão dele, descrição "Coca"; `5 coca delivery` → Delivery; nos itens vale a categoria escrita no item, senão a padrão do marcador, senão a de antes do "=". Correções no caminho: a busca não escapava `%` e `_` (o Npgsql usa `ESCAPE ''` por padrão; agora o escape vai explícito), e a lista de marcadores não atualizava quando os totais chegavam. Testado: 425 testes unitários, Bruno completo na dev API (242 requests, 494 testes, pasta Tag nova), `has-pending-model-changes` limpo, build de produção, e no navegador da dev: conversão de uma subcategoria pela tela, os três jeitos do lançamento rápido, filtro por marcador (soma só o item da compra mista) e editar e salvar sem perder o marcador.

## Versão 1.2 — atalhos e Telegram

Pedidos em 11/12/2026: lançar com um clique o que se repete (Coca no Picpay a 8,75) e ver pelo celular como está o mês sem o PC ligado. Para ver pelo celular foi escolhido o **resumo no Telegram** (no lugar de uma página na nuvem ou de uma planilha no OneDrive), porque o mesmo bot pode ganhar outras funções depois. Aprovado em 11/12/2026, com o lançamento rápido pelo bot junto (as duas funções do Telegram já na 1.2). Ordem: os atalhos, depois o resumo no Telegram até onde não precisa do bot, e aí o usuário cria os bots; o lançamento pelo bot vem depois disso. A tag `v1.1.0` sai quando o usuário aprovar a 1.1.

### `feat/shortcuts`
Atalho = um lançamento pronto que se repete.
- **O que guarda:** nome (ex.: "Coca Picpay"), tipo, conta, categoria, marcador, valor e descrição. Sem data: vale a de hoje. Sem itens (compra mista fica de fora nesta versão).
- **Valor em branco vale:** o atalho preenche o resto e o cursor vai para o valor (ex.: "Uber Nubank", cada corrida com um preço).
- **Uso:** uma fileira de botões logo abaixo do lançamento rápido. O clique preenche o lançamento rápido com tudo (data de hoje) e o Enter, ou "Salvar", confirma. São dois toques e dá para conferir antes de salvar.
- **Cadastro:** "Salvar como atalho" no lançamento rápido, a partir do que está preenchido, e a tela Cadastros › Atalhos para editar, excluir e mudar a ordem (↑/↓). Até 12 atalhos.
- Commits:
  - [x] `feat: shortcut entity`
  - [x] `feat: shortcut crud` (conta, categoria e marcador precisam ser do usuário; a categoria precisa ser do tipo do atalho)
  - [x] `feat: shortcuts page`
  - [x] `feat: shortcuts on the quick entry`
  - [x] `misc: bruno files updated`
  - [x] `misc: roadmap updated`

> Feito: `api/Shortcut` (CRUD e `PUT api/Shortcut/order` com a lista inteira na ordem nova), até 12 por usuário, nome único sem diferenciar maiúsculas; conta, categoria e marcador precisam ser do usuário, a categoria do tipo do atalho, e marcador só em despesa. Excluir a conta exclui os atalhos dela; excluir a categoria ou o marcador deixa o atalho sem ele. Tela: Cadastros › Atalhos (lista na ordem dos botões, ↑/↓ para mudar, painel para criar e editar) e, no lançamento rápido, a fileira de botões (aparece mesmo com ele fechado) e "Salvar como atalho" a partir do que está preenchido (pede só o nome; Enter cria sem lançar). O clique num atalho preenche tudo com a data de hoje e põe o foco no Salvar (o Enter confirma) ou, no atalho sem valor, no campo Valor. Testado: 434 testes unitários, Bruno completo na dev API (250 requests, 507 testes, pasta Shortcut nova), `has-pending-model-changes` limpo, build de produção, e no navegador da dev: criar pelo lançamento rápido, usar (clique → Enter lançou −8,75), criar um sem valor pela tela (foco no Valor) e reordenar.

### `feat/telegram-summary`
Painel do mês num chat do Telegram, sempre atualizado.
- **Bot:** criado pelo usuário no @BotFather. São **dois bots**, um do app real e um da dev, porque dois apps não podem ler o mesmo bot ao mesmo tempo. O usuário cola cada token no `.env` do Docker e nos user-secrets da dev; sem token, o app funciona normalmente e só não fala com o Telegram.
- **Sem endereço público:** o app pergunta ao Telegram de tempos em tempos se há mensagens novas (long polling). Por isso só responde com o PC ligado, que é justamente quando os dados mudam. O que já chegou fica no celular.
- **Vincular:** na tela Configurações › Telegram, o app mostra um link `t.me/<bot>?start=<código>` (código de uso único, vale 10 minutos). No celular, abrir e tocar em Iniciar liga o chat ao usuário. Outro chat que escrever para o bot recebe "não autorizado" e nenhum dado.
- **Painel fixado:** uma mensagem fixada no chat que o bot **edita** cerca de 5 minutos depois do último lançamento (para juntar vários). É sempre o retrato atual, sem encher o chat:
  - restante do mês (o mesmo da Início), com receitas e despesas até agora;
  - despesas fixas que ainda vêm no mês;
  - fatura aberta de cada cartão (valor e vencimento);
  - saldo de cada conta;
  - "atualizado em dd/mm hh:mm", para saber de quando é.
- **Comandos** (com o PC ligado): `/resumo` manda o painel numa mensagem nova, `/mes` mostra o gasto do mês por categoria, `/marcadores` mostra o gasto do mês por marcador. É a base para outras funções do bot depois (ex.: lançar um atalho por um botão no chat).
- **Privacidade:** o Telegram recebe só os valores do resumo, não o banco; o token fica fora do git.
- Commits:
  - [x] `feat: telegram link entity` (chat ligado ao usuário, mensagem fixada, código de vínculo)
  - [x] `feat: telegram bot client` (envio, edição e fixação de mensagens e leitura das novas; desligado sem token)
  - [x] `feat: telegram link flow` (gerar o código, `/start <código>`, desvincular)
  - [x] `feat: summary message` (o texto do painel, com testes unitários)
  - [x] `feat: pinned summary refresh` (aviso a cada lançamento salvo → edita o painel depois de 5 minutos; comandos)
  - [x] `feat: telegram settings page`
  - [x] `misc: bruno files updated`
  - [x] `misc: roadmap updated` (com o passo a passo do bot no README)

> Feito (11/12/2026). Bots criados pelo usuário (`finances_eric_bot` para o app real, `finances_eric_dev_bot` para a dev; passo a passo no README, seção Telegram). API: `GET api/Telegram` (situação), `POST api/Telegram/link` (código de 10 letras e números, vale 10 minutos, um novo substitui o anterior), `DELETE api/Telegram` (desvincular) e `POST api/Telegram/refresh` (atualizar o painel já). O bot lê as mensagens por long polling enquanto a API roda; sem `Telegram:BotToken` nada disso liga e a tela avisa. Cada salvamento que mexe em dinheiro (lançamento, conta, despesa fixa, categoria, marcador, salário) marca o resumo do usuário como alterado; uma volta a cada 15 s edita a mensagem fixada quando a última marca tem 5 minutos, e uma vez por dia atualiza mesmo sem mudança (o que depende da data). Se a mensagem fixada sumiu do chat, o bot manda e fixa outra. O painel mostra restante com receitas e despesas, as fixas que ainda vêm no mês (já contadas no restante), por cartão a fatura aberta e a fechada ainda não paga, e o saldo das contas e da carteira com total. `/resumo` atualiza o fixado e manda uma cópia; `/mes` e `/marcadores`; outro texto mostra a ajuda. O `compose.yaml` passa `TELEGRAM_BOT_TOKEN` e `TELEGRAM_BOT_USERNAME` do `.env`. Testado: 462 testes unitários, Bruno completo na dev API com e sem token (257 requests, 519 testes, pasta Telegram nova), build de produção, e o fluxo inteiro contra um Telegram falso local (vincular por `/start`, código errado ou reusado recusado, outro chat "não está ligado", painel enviado e fixado, editado 1 minuto depois de uma despesa, comandos, desvincular), inclusive pela tela. Depois, com o bot real da dev no celular: vínculo pelo link, resumo enviado e fixado, `/resumo`, e o fixado editado sozinho 5 min 13 s depois de apagar uma despesa (sem comando). Esse teste achou dois ajustes: o token de verdade tem `:` e precisava de `./` na frente do caminho (com teste unitário) e os valores ganharam "R$". Por isso `feat: telegram bot client`, `feat: summary message` e `feat: telegram settings page` têm um segundo commit com o mesmo nome. O bot do app real passa a funcionar no próximo rebuild do Docker, com o token no `.env`.

### `feat/telegram-quick-entry`
Lançar pelo chat do bot, como no lançamento rápido do app.
- **Texto:** mandar `8,75 coca picpay` (ou `15 comida picpay = 10 monster + 5 pdq`) responde com o que foi entendido (valor, conta, categoria, marcador, data, descrição) e os botões **Salvar** e **Cancelar**. Só salva no toque em Salvar. Faltando valor ou conta, a resposta diz o que falta.
- **Mesmas regras do app:** o lançamento rápido é reescrito no servidor (hoje ele existe só na tela), com os mesmos casos testados dos dois lados: apelidos, marcadores e a categoria padrão deles, compra mista com "=" e "+", "ontem" e datas.
- **Data da mensagem:** com o PC desligado, as mensagens esperam no Telegram (até 24 horas) e são lidas quando ele liga; o lançamento leva a data em que a mensagem foi enviada, não a da leitura.
- **Atalhos:** `/atalhos` mostra os atalhos como botões; o toque mostra o lançamento e pede Salvar, como no texto. Atalho sem valor pede o valor na próxima mensagem.
- Commits:
  - [x] `feat: quick entry parser on the server`
  - [x] `feat: telegram quick entry`
  - [x] `feat: shortcuts in telegram`
  - [x] `misc: bruno files updated`
  - [x] `misc: roadmap updated`

> Feito (11/12/2026). O lançamento rápido foi reescrito no servidor (`Features/QuickEntry/QuickEntryParser.cs`), com as mesmas regras de `quickParser.ts`: nome ou apelido inteiro e em sequência (o mais longo ganha, então "picpay saldo" não vira "picpay"), marcador com a categoria padrão dele, categoria de receita descarta o marcador, primeiro valor e primeira data ("hoje", "ontem", "anteontem", dd/mm, dd/mm/aaaa), palavras de enfeite ("reais", "conto"), compra mista com "=" e "+" (item sem categoria herda a de antes do "=", sem total soma os itens). Os testes ficaram só do lado do servidor (32 casos do parser), porque o front não tem testes unitários; um comentário nos dois arquivos pede que uma mudança num vá para o outro. `QuickEntryService` monta a prévia com os nomes ("Comida › Bebidas"), diz o que falta (valor, conta, itens da compra mista: 2 a 20, cada um com valor e categoria, somando o total) e salva pelos serviços de despesa e receita de sempre, com as mesmas validações. `POST api/QuickEntry/parse` só interpreta (para o Bruno). No bot: texto que não é comando vira a prévia com **Salvar** e **Cancelar**; a data é o dia em que a mensagem foi enviada, em Brasília. As prévias esperando o toque ficam na memória por até um dia: um segundo toque, ou um toque depois de reiniciar o app, responde "expirou" e não lança de novo. `/atalhos` mostra os atalhos em botões (dois por linha, com o valor ou "R$ ?"); o toque lança para hoje e, no atalho sem valor, o bot pergunta "Quanto foi?" e a próxima mensagem, se for um valor, completa o atalho (outro texto vira um lançamento normal). A tela Telegram explica como lançar. Testado: 520 testes unitários, Bruno completo na dev API (262 requests, 531 testes, pasta QuickEntry nova) e, com o bot real da dev no celular: `8,75 cocat picpay` salvo com categoria e marcador, compra mista com "ontem" salva em 10/12 com 2 itens, `/atalhos` → Uber sem valor → `23,50` salvo, e `coca` respondendo que faltam o valor e a conta (conferido no banco da dev).


### Versão 1.2.0 (`release/1.2.0`)
- [x] `feat: app version 1.2.0`
- [x] `misc: roadmap updated`

> Feito (11/12/2026), aprovado pelo usuário depois de usar a 1.1 e a 1.2. A tag `v1.1.0` marca o merge de `feat/tags` (`af58b09`), só como ponto no histórico: naquele commit a versão nos arquivos ainda era 1.0.0, e não há backup nem imagens dela (o banco real já tem as tabelas da 1.2). A release completa é a `v1.2.0`: versão 1.2.0 no `package.json` e no `Finance.csproj` (rodapé do menu), backup `-Label v1.2.0` e imagens `finance-api:1.2.0` e `finance-web:1.2.0`. As imagens e o backup da 1.0.0 continuam guardados para voltar, se precisar.

## Versão 1.3 — transferências fixas

Pedido em 11/12/2026: o salário cai no Itaú e todo dia 1 vai por Pix para o Picpay saldo. Hoje isso é uma transferência lançada à mão todo mês. Aprovado em 11/12/2026.

### `feat/recurring-transfers`
Transferência fixa = uma transferência entre contas do usuário que se repete todo mês, como a despesa fixa.
- **O que guarda:** de qual conta, para qual conta, dia do mês, descrição, início e fim opcional (mês e ano, como nas fixas). Contas do tipo Conta ou Dinheiro (pagar fatura de cartão continua pelo "Pagar" da tela Faturas).
- **Valor:** um valor fixo, ou **"o valor da receita fixa"** escolhida (ex.: o salário). Nesse caso a transferência sai com o líquido da receita do mês, quando ela for gerada: se o holerite mudar o líquido, a transferência acompanha. Se a receita do mês ainda não existir, a transferência espera por ela.
- **Geração:** igual às despesas e receitas fixas: o lançamento do mês aparece sozinho no dia, já como transferência comum (dá para editar ou apagar aquele mês sem mexer na fixa).
- **Tela:** Cadastros › Transferências fixas (ou junto das despesas fixas), com criar, editar, encerrar e excluir.
- **Telegram e resumo:** nada muda no restante do mês (transferência não é gasto nem receita); os saldos das contas no resumo passam a vir certos sem lançar o Pix.
- Commits:
  - [x] `feat: recurring transfer entity`
  - [x] `feat: recurring transfer crud`
  - [x] `feat: recurring transfer generation` (inclui o valor vindo da receita fixa)
  - [x] `feat: recurring transfers page`
  - [x] `misc: bruno files updated`
  - [x] `misc: roadmap updated`

> Feito (11/12/2026). Tabela `RecurringTransfers` (migration `AddRecurringTransfers`): de, para, dia, descrição, início e fim, e **ou** um valor fixo **ou** a receita fixa de onde vem o valor (o banco garante um dos dois, e contas diferentes). A transferência gerada aponta para a fixa (`RecurringTransferId`, um por data); excluir a fixa mantém o que ela gerou. `api/RecurringTransfer` (CRUD e `POST .../generate`): só contas do tipo Conta ou Dinheiro, do usuário. A geração roda depois das receitas fixas (ela mesma chama a geração delas antes): com valor fixo, um lançamento por mês no dia, como as despesas fixas; com receita fixa, vai o que ela trouxe no mês (a receita gerada, ou o líquido dos holerites do salário dela com data no mês), no dia da transferência ou no dia em que a receita entrou, se for depois. Sem a receita do mês atual, o mês espera e a próxima geração tenta de novo; um mês passado sem receita é pulado. Uma receita fixa usada por uma transferência fixa não pode ser excluída (409), e uma conta usada por ela também não. O app gera as transferências ao abrir (logo depois das receitas fixas), ao salvar uma receita fixa e ao salvar a transferência; o resumo do Telegram também gera antes de montar. Tela Cadastros › Transferências fixas: lista com de → para, dia, período e valor (o previsto, com "valor de Salário" quando vem da receita), e o painel com Valor fixo ou "O valor de uma receita fixa". Testado: 541 testes unitários, Bruno completo na dev API (272 requests, 548 testes, pasta RecurringTransfer nova), `has-pending-model-changes` limpo, build de produção, e no navegador da dev: transferência criada a partir da receita fixa do salário de teste, lançada na hora com 3.200,00 em 05/12 (o salário entrou dia 05, depois do dia 1 escolhido), conferida no banco; excluir a receita fixa em uso respondeu 409 e gerar de novo não duplicou.

### Versão 1.3.0 (`release/1.3.0`)
- [x] `feat: app version 1.3.0`
- [x] `misc: roadmap updated`

> Feito (11/12/2026), pedido pelo usuário ao aprovar a atualização do app real. Versão 1.3.0 no `package.json` e no `Finance.csproj` (rodapé do menu), tag `v1.3.0`, backup `-Label v1.3.0` (tirado antes do rebuild, ainda sem a migration `AddRecurringTransfers`) e imagens `finance-api:1.3.0` e `finance-web:1.3.0`. As imagens 1.0.0 e 1.2.0 continuam guardadas.

### `feat/telegram-closing-date`
Pedido em 13/12/2026: mostrar a data de fechamento da fatura também no Telegram (a tela Faturas já mostra "fecha dd/mm · vence dd/mm").
- [x] `feat: closing date on the telegram summary`
- [x] `misc: roadmap updated`

> Feito (13/12/2026): no resumo fixado, a fatura aberta de cada cartão diz quando fecha e quando vence, como na tela Faturas ("Nubank: aberta R$ 243,99 (fecha 05/01, vence 12/01)"). Sem migration. Testado: 541 testes unitários (o do texto do resumo com o fechamento) e, na dev contra o Telegram falso local, o resumo enviado com "aberta R$ 10,00 (fecha 29/12, vence 05/01)".

### Versão 1.3.1 (`release/1.3.1`)
- [x] `feat: app version 1.3.1`
- [x] `misc: roadmap updated`

> Feito (13/12/2026), pedido pelo usuário: leva a data de fechamento no Telegram ao app real. Versão 1.3.1 no `package.json` e no `Finance.csproj`, tag `v1.3.1`, backup `-Label v1.3.1` e imagens `finance-api:1.3.1` e `finance-web:1.3.1`.

### `feat/telegram-refresh-on-entry`
Pedido em 15/12/2026: lançar pelo bot e já ver o fixado atualizado, sem esperar os 5 minutos e sem mandar `/resumo` (que põe uma cópia no chat).
- [x] `feat: summary refreshed right after a telegram entry`
- [x] `misc: roadmap updated`

> Feito (15/12/2026): sem migration. Ao tocar em **Salvar** numa prévia (texto ou atalho), depois do "✅ Lançado" o bot edita a mensagem fixada na hora, sem mandar nada novo no chat; a marca de alterado é lida de novo do banco antes, para ser limpa e a volta de 15 s não editar outra vez 5 minutos depois. Se a atualização falhar, o lançamento continua salvo e a marca fica para a volta tentar depois. Lançamentos feitos no app seguem com os 5 minutos (vários seguidos viram uma atualização só). A ajuda do bot e a tela Telegram dizem isso. Testado: 543 testes unitários (2 novos: o fixado editado logo depois de salvar, sem mensagem nova, e a falha na atualização ainda dizendo "Lançado") e a API contra o Telegram falso local: o fixado editado 530 ms depois do toque em Salvar, com o restante já em −R$ 8,75 e nenhuma mensagem nova; a marca de alterado ficou limpa.

## Versão 1.4 — quantidade nos marcadores

Anotado pelo usuário em 16/12/2026: `5,75 pdq picpay = 3*pdq`, ou seja, uma compra de 5,75 com 3 pães de queijo. Com a quantidade, o marcador passa a dizer quantas unidades foram no mês e quanto saiu cada uma, e não só quantas compras. Aprovado em 16/12/2026.

### `feat/tag-quantity`
- [x] `feat: quantity on expenses and items`
- [x] `feat: quick entry quantity`
- [x] `feat: quantity field on transactions and items`
- [x] `feat: units and price per unit on tags`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito (16/12/2026): migration `AddExpenseQuantity` com a coluna Quantity (1 a 999) na despesa e no item; o que já existia fica com 1. A API recebe `quantity` opcional (vazio vale 1, também no PUT) e recusa quantidade numa despesa com itens, onde cada item tem a sua. A edição em lote mantém a quantidade de cada lançamento.
> - **Lançamento rápido** (app e bot, as mesmas regras e testes): `3*pdq`, `3 * pdq` ou `3×pdq` em qualquer lugar do texto; um item só depois do "=", com quantidade e sem valor (`5,75 pdq picpay = 3*pdq`), vira a quantidade do lançamento; na compra mista, cada item tem a sua (`15 picpay = 2*coca 9 + 3*pdq 6`). Um número sozinho continua sendo o valor, e numa receita a quantidade não vale.
> - **Telas:** campo Quantidade no lançamento rápido e no painel (com "R$ x cada" embaixo) e em cada item; a lista mostra "# 3× Pão de queijo" (ou "3 un." sem marcador).
> - **Marcadores:** a tela mostra embaixo do gasto "23 un. · R$ 1,91 cada"; no `/marcadores` do bot, "(8 vezes · 23 un. · R$ 1,91 cada)", com as unidades só quando alguma quantidade foi escrita.
> - **Testado:** 559 testes unitários (parser, serviço, bot), o parser do app compilado e rodado nos mesmos casos, a API de dev de ponta a ponta (parse, criar, ler, lista, totais do marcador antes e depois, mista com quantidade por item, as duas recusas, PUT sem quantidade voltando a 1) e o Bruno completo (275 requests, 555 testes). Ainda não visto na tela: a conta de teste da dev precisa de login no navegador.
> - Fica de fora: quantidade em atalhos.

### Versão 1.4.0 (`release/1.4.0`)
- [x] `feat: app version 1.4.0`
- [x] `misc: roadmap updated`

> Feito (16/12/2026), pedido pelo usuário: leva a quantidade nos marcadores ao app real. Versão 1.4.0 no `package.json` e no `Finance.csproj`, tag `v1.4.0`, backup `-Label v1.4.0` (antes da migration `AddExpenseQuantity`) e imagens `finance-api:1.4.0` e `finance-web:1.4.0`.

### `fix/month-filters-and-group-dot`
Pedido em 20/12/2026: na tela Início, os filtros Conta e Categoria estavam colados na borda do painel; e, na lista de categorias, a bolinha do grupo deveria ser um pouco maior que a das subcategorias (ex.: Lazer maior que Hardware e IA).
- [x] `fix: month filters aligned with the panel`
- [x] `feat: bigger dot for category groups`
- [x] `misc: roadmap updated`

> Feito (20/12/2026): sem migration. Os filtros ganharam o mesmo recuo do título do painel. Nas opções de categoria, o grupo (a categoria de cima) tem a bolinha de 11 px e as subcategorias continuam com 8 px, na lista e no campo depois de escolher, em todas as telas que usam a lista de categorias. Testado: `tsc`, lint e prettier, e visto no navegador da dev (filtros alinhados ao título e bolinhas dos grupos maiores na lista).

### `feat/savings-without-target`
Pedido e aprovado em 20/12/2026: um cofrinho que só vai guardando, sem meta (hoje é preciso inventar uma meta enorme).
- **Meta opcional:** com meta, tudo como hoje; sem meta, só o guardado e o guardado no mês. O prazo só vale com meta (prazo sem meta → 400).
- **Tabela:** sem meta, Progresso, Meta e Por mês mostram "só guardando" e "—"; o painel passa a se chamar Cofrinhos.
- **Novo e editar:** escolha "Com meta | Só guardando"; Meta e Prazo só aparecem com meta.
- **Tirar a meta** deixa o cofrinho como "só guardando"; **Tirar dos cofrinhos** é o que o "Tirar a meta" fazia (a conta e o dinheiro ficam).
- **Banco:** `TargetAmount` passa a aceitar vazio (migration `AllowSavingsGoalWithoutTarget`); o check "> 0" continua para quando há meta.
- Commits:
  - [x] `feat: savings goal without target amount`
  - [x] `feat: savings without target on the cofrinhos page`
  - [x] `misc: bruno files updated`
  - [x] `misc: roadmap updated`

> Feito (20/12/2026). Migration `AllowSavingsGoalWithoutTarget`: `TargetAmount` aceita vazio, e o check novo `CK_SavingsGoals_TargetDate` não deixa um prazo sem meta. O "> 0" continua valendo, porque o vazio passa nele. O Down tira dos cofrinhos os que estão sem meta (as contas ficam). Na API, o `PUT` sem `targetAmount` cria ou deixa o cofrinho "só guardando" (meta e prazo vazios), e prazo sem meta → 400. Na resposta, `targetAmount`, `remaining` e `progress` vêm `null`, e `reached` vem `false`.
> - **Tela:** o painel passa a se chamar Cofrinhos. Sem meta, a tabela mostra "só guardando" e "—", e o painel do cofrinho mostra só o Guardado e o Guardado este mês. O "Com meta | Só guardando" aparece no Novo cofrinho e na seção Meta. Tirar a meta = escolher Só guardando e Salvar (com um aviso de que o dinheiro não muda). O botão vermelho virou "Tirar dos cofrinhos".
> - **Testado:** 563 testes unitários (4 novos), `has-pending-model-changes` limpo, migration aplicada na finance_dev, Bruno completo na dev API (276 requests, 558 testes; "without Amount" virou "with Date but no Amount" e há o novo "Just Saving") e build de produção do front. No navegador da dev, o cofrinho "Reserva" foi criado só guardando com 2.500,00 e recebeu 300,00 (2.800,00, 300,00 no mês). Com a meta de 4.000,00 foi a 70%; ao voltar para Só guardando, ficou com os mesmos 2.800,00.
> - O app real ainda não tem essa migration: vai numa próxima versão, quando for pedida.

### `feat/savings-preview-on-sobra`
Pedido em 20/12/2026 (opção A das duas propostas): no card Sobra do Início, uma prévia de quanto um cofrinho teria se a sobra do mês entrasse nele ou, se a sobra for negativa, saísse dele para fechar o mês. É só uma conta: nada é lançado.
- [x] `feat: savings preview on the sobra card`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), só no front e sem migration. Embaixo do "gastou x% do que entrou" aparece "Reserva ▾ 2.800,00 → 1.757,01", só no mês atual e só se houver algum cofrinho.
> - **A conta:** saldo do cofrinho + sobra − o que já foi guardado nos cofrinhos este mês (transferência não é despesa, então esse dinheiro já saiu da conta e senão contaria duas vezes). Com a sobra negativa, isso dá quanto fica depois de tirar do cofrinho o que falta. O resultado fica vermelho se o cofrinho não cobrir. Passando o mouse, um texto explica a conta.
> - **O cofrinho:** o "▾" troca de cofrinho, e a escolha fica guardada neste navegador. Sem escolha, vale o que tem mais dinheiro.
> - **Testado:** `tsc`, lint, prettier, build de produção e, no navegador da dev:
>   - com sobra de +4.257,01 e 300,00 já guardados: Reserva 2.800,00 → 6.757,01;
>   - com uma despesa de teste de 5.000,00 (sobra −742,99): Reserva → 1.757,01, e Porta (1.000,00) → −42,99 em vermelho;
>   - a escolha continua depois de recarregar, e em novembro a linha não aparece.

### Versão 1.4.1 (`release/1.4.1`)
- [x] `feat: app version 1.4.1`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), pedido pelo usuário: leva ao app real os filtros alinhados e a bolinha maior do grupo, o cofrinho sem meta e a prévia do cofrinho no card Sobra. Versão 1.4.1 no `package.json` e no `Finance.csproj`, tag `v1.4.1`, backup `-Label v1.4.1` (`finance-2026-12-20_2114-v1.4.1.dump`, antes da migration `AllowSavingsGoalWithoutTarget`) e imagens `finance-api:1.4.1` e `finance-web:1.4.1`. Conferido na finance_db: a migration foi aplicada (`TargetAmount` aceita vazio, os checks `CK_SavingsGoals_TargetAmount` e `CK_SavingsGoals_TargetDate` estão lá e não havia cofrinhos), o front em :3000 serve a 1.4.1 e a API responde (401 sem login).

### `feat/savings-withdraw`
Pedido em 20/12/2026, já usando a 1.4.1: no cofrinho só dava para guardar, faltava tirar.
- [x] `feat: withdraw from a cofrinho`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), só no front. A seção "Guardar" virou "Movimentar", com "Guardar | Tirar". Tirar é uma transferência do cofrinho para outra conta sua ("Vai para", com a descrição "Tirar: Nome"), e não passa do que o cofrinho tem. Em "Sai de" e "Vai para", as contas comuns vêm antes dos outros cofrinhos, então a sugerida é uma conta comum. Testado: `tsc`, lint, prettier, build de produção e, na dev, Reserva 2.800,00 − 500,00 = 2.300,00 (no mês, 300,00 entraram e 500,00 saíram: −200,00), e 9.999,00 recusado com "O cofrinho tem 2.800,00.".

### Versão 1.4.2 (`release/1.4.2`)
- [x] `feat: app version 1.4.2`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), pedido pelo usuário: leva o "Guardar | Tirar" do cofrinho ao app real. Versão 1.4.2 no `package.json` e no `Finance.csproj`, tag `v1.4.2`, backup `-Label v1.4.2` (`finance-2026-12-20_2136-v1.4.2.dump`) e imagens `finance-api:1.4.2` e `finance-web:1.4.2`. Sem migration. Conferido: o front em :3000 serve a 1.4.2, com o "Vai para", e a API responde (401 sem login).

### `feat/savings-outside-app`
Pedido em 20/12/2026, já usando a 1.4.2: guardar 4.000 no cofrinho deixou o Itaú salário em −3.000. O usuário não acompanha o saldo das contas correntes, só cofrinhos e dívidas. E o "Saldo atual" do cartão somava parcelas até 2027.
- [x] `feat: fora do app and balance up to today`
- [x] `feat: fora do app and upcoming on the front`
- [x] `misc: bruno files updated`
- [x] `misc: roadmap updated`

> Feito (20/12/2026). **Fora do app:** uma conta escondida por usuário (`AccountType.External`, criada no primeiro uso), que nunca aparece na lista de contas, por id, nos resumos nem no Telegram, e não pode ser criada nem editada pela API. Novo `POST api/SavingsGoal/{accountId}/movement` (`amount`, `date`, `withdraw`, `otherAccountId` opcional): sem conta, o outro lado é "Fora do app", e nenhuma conta acompanhada muda. Na tela, "Fora do app" é o padrão em "Sai de" e "Vai para"; em Lançamentos o movimento aparece como "Reserva → Fora do app" e pode ser editado. **Saldo até hoje:** o saldo da conta (e do cofrinho, e do Telegram) conta só o que tem data até hoje, em Brasília; o resto vem em `upcoming`, e Contas mostra embaixo "− R$ X em parcelas futuras" (cartão) ou "depois de hoje". Testado: 568 testes unitários (5 novos), Bruno completo na dev (279 requests, 564 testes; os 3 que tinham data em 2031/2032 passaram a olhar o `upcoming`), build de produção e, na dev, Guardar 7,00 e Tirar 10,00 da Reserva com "Fora do app" (2.300,00 → 2.297,00), sem a conta aparecer em Contas.

### Versão 1.4.3 (`release/1.4.3`)
- [x] `feat: app version 1.4.3`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), pedido pelo usuário: leva o "Fora do app" e o saldo até hoje ao app real. Versão 1.4.3 no `package.json` e no `Finance.csproj`, tag `v1.4.3`, backup `-Label v1.4.3` (`finance-2026-12-20_2157-v1.4.3.dump`) e imagens `finance-api:1.4.3` e `finance-web:1.4.3`. Sem migration (o tipo da conta é texto). Conferido: o front em :3000 serve a 1.4.3, com o "Fora do app", e a API responde (401 sem login).

### `fix/savings-preview-sobra`
Pedido em 20/12/2026, já usando a 1.4.3: a prévia no card Sobra mostrava "4.000,00 → −396,21". Ela descontava o que entrou no cofrinho no mês (até o que veio de "Fora do app"), e a seta parecia dizer que o cofrinho ia virar negativo. O usuário paga as contas por fora do cofrinho: ele só recebe o que sobra ou cobre o que falta.
- [x] `fix: savings preview is the cofrinho plus the sobra`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), só no front. A prévia agora é cofrinho + Sobra, sem descontar nada, e mostra o que entra ou sai: "4.000,00 − 367,31 → 3.632,69". Em card estreito, quebra entre as partes, nunca no meio de um valor. Testado: `tsc`, lint, prettier, build de produção e, na dev, Porta 1.000,00 − 742,99 → 257,01.

### Versão 1.4.4 (`release/1.4.4`)
- [x] `feat: app version 1.4.4`
- [x] `misc: roadmap updated`

> Feito (20/12/2026), pedido pelo usuário: leva a prévia corrigida do card Sobra ao app real. Versão 1.4.4 no `package.json` e no `Finance.csproj`, tag `v1.4.4`, backup `-Label v1.4.4` (`finance-2026-12-20_2223-v1.4.4.dump`) e imagens `finance-api:1.4.4` e `finance-web:1.4.4`. Sem migration. Conferido: o front em :3000 serve a 1.4.4 e a API responde (401 sem login). Dados, com o aval do usuário: o cofrinho Picpay saldo passou a ser só os 4.000,00 guardados, sem nada do salário. Saldo inicial 4.000,00; apagados a correção "Guardar: Picpay saldo" de 2.131,87 (vinda de Fora do app) e o "Pix de salário" de 1.897,03 (o salário fica no Itaú salário). As parcelas do Biggs o usuário já tinha passado para o cartão Picpay. Script transacional, ensaiado numa cópia e com backup antes (`finance-2026-12-20_2225-before-cofrinho-cleanup.dump`); as outras contas não mudaram.

### `fix/sidebar-secondary-bottom`
Pedido em 25/12/2026, já usando a 1.4.4: separar o que se usa todo dia (Início a Importar) dos cadastros na barra lateral.
- [x] `fix: cadastros at the bottom of the sidebar`
- [x] `misc: roadmap updated`

> Feito (25/12/2026), só no front. Início a Importar continuam em cima; Cadastros e Configurações, com os subtítulos, ficam embaixo, logo acima do usuário. Em janela baixa, só o menu rola (antes o rodapé com o tema e a versão saía da tela). Testado: `tsc`, lint, prettier, build de produção e, na dev, janelas de 944, 640 e 600 px de altura, nos temas claro e escuro.

### `misc/user-manual`
Pedido em 24/12/2026: um manual simples, do tipo "quero fazer X, faço assim".
- [x] `misc: user manual`
- [x] `misc: readme updated`
- [x] `misc: roadmap updated`

> Feito (25/12/2026). `MANUAL.md` na raiz: 24 situações com o passo a passo e os nomes dos botões, incluindo descontar uma compra do pix que se deve a alguém (**Estornar**, com a pessoa em **Voltou para**). O README ganhou o que o app faz, o link do manual e o que estava desatualizado (frontend "in progress", bot). Testado: o caso do desconto na dev de ponta a ponta, links do índice e rótulos conferidos com o código. O bot do Telegram e o texto de **Copiar resumo** foram conferidos só no código.

### Versão 1.4.5 (`release/1.4.5`)
- [x] `feat: app version 1.4.5`
- [x] `misc: roadmap updated`

> Feito (25/12/2026), pedido pelo usuário: leva a barra lateral separada ao app real, junto com o manual. Versão 1.4.5 no `package.json` e no `Finance.csproj`, tag `v1.4.5`, backup `-Label v1.4.5` (`finance-2026-12-25_1617-v1.4.5.dump`) e imagens `finance-api:1.4.5` e `finance-web:1.4.5`. Sem migration. Conferido: 568 testes unitários, o front em :3000 serve a 1.4.5, a API responde (401 sem login) e as despesas da finance_db ficaram idênticas.

## Versão 1.5 — o bot que avisa (proposta, aguardando aval)

Ideias anotadas em 16/12/2026 e detalhadas a pedido do usuário. Ordem proposta: Desfazer (pequeno), avisos de fatura (cria a base de avisos) e fechamento do mês (usa essa base). Regra para todos os avisos: o bot só fala com o Telegram enquanto o PC está ligado; um aviso que caiu num dia de PC desligado sai quando ele volta, se ainda fizer sentido, e nunca sai duas vezes.

### `feat/telegram-undo`
- **O quê:** a mensagem "✅ Lançado" ganha um botão **↩️ Desfazer**, que vale por **10 minutos** depois de salvar.
- **Ao tocar:** o lançamento é excluído pelas mesmas regras do app, a mensagem vira "↩️ Desfeito: …" e o fixado é atualizado na hora.
- **Recusas, com o botão tirado da mensagem:**
  - passaram os 10 minutos: "Passou o tempo; exclua pelo app";
  - o lançamento foi alterado ou excluído no app nesse meio-tempo.
- **Reinício do PC:** o prazo é contado pelo horário de criação gravado no banco, então o Desfazer continua valendo depois de reiniciar o PC dentro dos 10 minutos.
- **Segurança:** só o chat ligado desfaz, e só lançamentos do próprio usuário.
- Commits:
  - [ ] `feat: undo button after a telegram entry`
  - [ ] `misc: roadmap updated`

### `feat/invoice-reminders`
- **Fatura fechou:** no dia do fechamento, uma mensagem com o valor final, o vencimento e os maiores gastos dela. Exemplo: "Picpay fechou: R$ 1.272,42, vence 05/01. Maiores: …".
- **Vence em 2 dias:** dois dias antes do vencimento, se ainda falta pagar. Exemplo: "Picpay vence 05/01 (sexta): faltam R$ 1.272,42". Pagar pela tela Faturas apaga o lembrete do dia seguinte.
- **Horário:** a partir das 9h (de Brasília), nunca de madrugada.
- **PC desligado no dia:** os dois avisos saem quando o PC liga, até o vencimento. Depois do vencimento não saem mais.
- **Sem repetir:** a tabela nova `TelegramNotices` guarda cada aviso enviado (usuário, tipo e qual fatura), com uma chave única.
- **Liga e desliga:** uma chave "Avisos de fatura" em Configurações › Telegram, ligada por padrão.
- Commits:
  - [ ] `feat: telegram notices entity`
  - [ ] `feat: invoice closing and due reminders`
  - [ ] `feat: notices switch on the telegram page`
  - [ ] `misc: bruno files updated`
  - [ ] `misc: roadmap updated`

### `feat/month-report`
- **O quê:** no dia 1, a partir das 9h, uma mensagem (não fixada) sobre o mês que terminou, comparando com o anterior:
  - receitas, despesas e quanto sobrou ou faltou, com os mesmos números da tela Ano (despesa de cartão conta no mês da fatura);
  - as 3 categorias que mais subiram e as 3 que mais caíram, em R$ e %;
  - os marcadores, com gasto e unidades (ex.: "Coca R$ 52,50 · 6 un. · antes R$ 35,00");
  - quanto ficou nos cofrinhos no mês.
- **A qualquer hora:** `/fechamento` mostra o do mês passado e `/fechamento 11/2026` o de um mês escolhido.
- **PC desligado no dia 1:** sai quando o PC liga, uma vez só, ainda dentro daquele mês. Usa os mesmos `TelegramNotices`.
- **Liga e desliga:** uma chave "Fechamento do mês" ao lado da dos avisos de fatura.
- Commits:
  - [ ] `feat: month report text`
  - [ ] `feat: month report on day one and /fechamento`
  - [ ] `misc: roadmap updated`

---

## Próximas implementações

> Combinado em 06/12/2026: antes do resto da Fase 2 vêm a **29 (`feat/payslip`)** e a **26 (`feat/recurring-income`)**, para o salário com descontos virar a receita do mês e o "restante" sair certo desde janeiro. Os commits serão detalhados ao iniciar cada uma (descrições nas Fases 2 e 3 abaixo).
>
> 29 feita. A 26 parte dela: a receita fixa ligada a um salário gera o holerite do mês a partir da sugestão (`/api/Payslip/draft`), e o líquido continua vindo do holerite; as outras receitas fixas geram a receita direto.

## Fase 2 — Cartão, parcelas e recorrências

Os commits de cada branch serão detalhados ao iniciar a fase (mesmo padrão: um commit por camada + bruno).

### 20. `refactor/feature-folders`
Reorganizar o backend por funcionalidade (`Features/Expense/...`) antes de crescer.
- [x] `refactor: shared infrastructure moved to shared folder`
- [x] `refactor: users and auth moved to feature folder`
- [x] `refactor: accounts and categories moved to feature folders`
- [x] `refactor: expenses, incomes, transactions and summary moved to feature folders`
- [x] `refactor: salaries, payslips and recurring incomes moved to feature folders`
- [x] `refactor: tests mirrored to feature folders`

> Feito: cada funcionalidade tem a sua pasta em `Features/` (Users, Accounts, Categories, Expenses, Incomes, Transactions, Summary, Salaries, Payslips, RecurringIncomes) com controller, service, repository, interfaces e DTOs, no namespace `Finance.Features.<Nome>`; o que todas usam (`BaseApiController`, exceções, `GlobalExceptionHandler`, paginação e filtro) foi para `Shared/`. Pastas no plural porque `Finance.Features.Expense` colidiria com a entidade `Expense`. `Entities/`, `Enums/`, `Data/` e `Migrations/` ficaram onde estavam (o modelo é compartilhado e as migrations apontam para esses namespaces). Os testes espelham a estrutura (`Finance.Tests/Features/<Nome>/`). Arquivos movidos com `git mv`; nenhum comportamento mudou: 168 testes unitários, Bruno completo (99 requests, 210 testes), nenhuma mudança no modelo do EF (`has-pending-model-changes`), `schema.d.ts` do front idêntico, imagem Docker compila e telas conferidas no navegador.

### 21. `feat/transfer`
Mover dinheiro entre contas sem contar como receita/despesa (ex.: guardar no cofrinho, pagar a fatura com a conta corrente). Entra no saldo das contas, mas não nos totais do resumo mensal.
- [x] `feat: transfer entity created and added to appdbcontext`
- [x] `feat: transfer dtos created`
- [x] `feat: migration transfer`
- [x] `feat: transfer repository created`
- [x] `feat: transfer service implemented`
- [x] `feat: account balance includes transfers`
- [x] `feat: transfer controller implemented`
- [x] `feat: transfers listed with transactions`
- [x] `feat: bruno files for transfer implemented`
- [x] `feat: transfers created and listed in the transactions page`

> Feito: `Transfer` (migration `AddTransferEntity`) com conta de origem, conta de destino, valor, data e descrição; as duas contas precisam ser do usuário e diferentes (também uma check constraint no banco) e nenhuma pode ser do tipo Pessoa (pagar uma pessoa é acerto, fica para o 30). CRUD em `api/Transfer` (lista com `from`, `to` e `accountId`, que pega os dois lados). O saldo da conta agora é `inicial + receitas − despesas + transferências recebidas − enviadas` (`totalTransferIn` e `totalTransferOut` na resposta); os resumos mensal, anual e de pessoas não mudaram, então transferência não conta como receita nem despesa. Conta com transferência não exclui (409) e não vira Pessoa (409). A lista unificada ganhou o tipo `Transfer` (`toAccountId`/`toAccountName`; filtrar por conta traz os dois lados; filtrar por categoria deixa de fora). Na tela Lançamentos: botão Transferir abre o painel (De, Para, valor, data e descrição; contas de pessoa ficam fora da lista), a linha mostra "Nubank → Cofrinho" com o valor sem sinal nem cor e não muda o saldo do dia; clicar abre o painel da transferência para editar, duplicar ou excluir; filtro de tipo "Transferências"; em lote, transferência só muda a data. Testado: 181 testes unitários, Bruno completo na dev API (115 requests, 239 testes) e no navegador (criar, editar, saldos das duas contas, totais do mês sem a transferência, excluir); as imagens Docker da API e do front compilam.

### 22. `feat/credit-card`
Conta do tipo cartão de crédito (Nubank, Picpay): limite e **dia de vencimento** (fixo até o usuário mudar; mudança vale a partir de uma fatura). O fechamento **não é fixo** (o banco varia, ex.: Picpay vence dia 5 e fechou em 29/12): guardar só uma **estimativa** em "dias antes do vencimento" (ex.: 7), usada para prever.
- [x] `feat: credit card entity created and added to appdbcontext`
- [x] `feat: credit card dtos created`
- [x] `feat: migration credit card`
- [x] `feat: credit card repository created`
- [x] `feat: credit card service implemented`
- [x] `feat: credit card controller implemented`
- [x] `feat: bruno files for credit card implemented`
- [x] `feat: credit card fields in the accounts page`

> Feito: `CreditCard` (migration `AddCreditCardEntity`), um por conta do tipo cartão (a chave é o id da conta; sai junto com a conta), com limite, dia de vencimento (1–31; 31 cai no último dia de meses curtos) e fechamento estimado em "dias antes do vencimento" (1–28), com check constraints no banco. `api/CreditCard`: lista, busca por conta, `PUT` cria ou substitui (conta de outro usuário → 404; conta que não é cartão → 400) e exclui. A resposta traz a **fatura aberta hoje** estimada (`estimatedClosingDate`/`estimatedDueDate`, no horário de Brasília): a primeira cujo fechamento vem depois de hoje; no dia do fechamento a compra já cai na fatura seguinte (ex.: vence dia 5, fecha 7 dias antes → em 07/12 fecha 29/12 e vence 05/01, o Picpay da planilha). O cálculo fica em `InvoiceDates`, para o 23 reaproveitar. Cartão com esses dados não troca de tipo (409); o app tira os dados antes quando o tipo muda. O "hoje em Brasília" foi para `Shared/BrasiliaClock` (as receitas fixas passaram a usar ele). "Mudança do vencimento vale a partir de uma fatura" fica para o 23: por enquanto, mudar o dia só muda a configuração; lá cada fatura guarda as suas datas. Tela Contas: num cartão, limite, vencimento e fechamento (os três juntos ou nenhum) e a fatura aberta estimada; a lista mostra "vence dia 5". Testado: 195 testes unitários, Bruno completo na dev API (126 requests, 258 testes) e no navegador (criar cartão com as datas, validação dos três campos, virar conta tira os dados, excluir); as imagens Docker da API e do front compilam.

### 23. `feat/invoice`
Faturas por ciclo de fechamento (não pelo mês do calendário): cada fatura tem a **sua** data de fechamento e vencimento — nasce da estimativa e pode ser ajustada para a data real que o banco mostrar; cada compra no cartão cai na fatura aberta; total da fatura (as colunas Nubank / Picpay); fechamento e pagamento da fatura (via transferência).
- [x] `feat: invoice entity created and added to appdbcontext`
- [x] `feat: invoice dtos created`
- [x] `feat: migration invoice`
- [x] `feat: invoice repository created`
- [x] `feat: invoice service implemented`
- [x] `feat: invoice dates adjusted to the real ones`
- [x] `feat: invoice payment via transfer`
- [x] `feat: invoice controller implemented`
- [x] `feat: bruno files for invoice implemented`
- [x] `feat: invoices page with totals by card`
- [x] `misc: roadmap updated`

> Feito: `Invoice` (migration `AddInvoiceEntity`): cada fatura guarda o **seu** fechamento e vencimento (vencimento depois do fechamento e um por cartão, no banco); sai junto com a conta do cartão. As compras não ficam ligadas à fatura: entram pelo período, do fechamento da fatura anterior até a véspera do seu fechamento (o dia do fechamento já é da próxima; a primeira começa um mês antes). Total = despesas do cartão no período − receitas no período (estornos); pago = soma das transferências ligadas à fatura (`Transfer.InvoiceId`, opcional, vira nulo se a fatura sumir); status calculado: aberta até a véspera do fechamento, depois fechada ou paga (nada a pagar = paga). `api/Invoice`: `POST generate` cria as que faltam de todo cartão com vencimento e fechamento (para frente até a aberta hoje e até a última compra, mesmo futura; para trás até cobrir a compra mais antiga), com lock por usuário e sem duplicar ao rodar de novo; as novas usam o vencimento e o fechamento atuais do cartão, as que já existem ficam com as suas datas (assim "mudar o vencimento vale a partir de uma fatura"). `GET` (filtro `accountId`, vencimento mais novo primeiro) e `GET {id}` trazem compras, estornos, total, pago, falta e quantidade. `PUT {id}` ajusta para as datas reais: fechamento e vencimento ficam entre os das faturas vizinhas (400 se não); as próximas faturas seguem a partir delas. `POST {id}/payments` paga com uma transferência da conta escolhida para o cartão, ligada à fatura (as mesmas regras de transferência); sem valor paga o que falta (nada a pagar → 400), sem data usa hoje em Brasília e a descrição padrão é "Fatura Picpay 01/2026". Editar uma transferência de pagamento para outro destino tira a ligação. Tela Faturas (menu principal; gera as que faltam ao abrir): por cartão a fatura atual e as fechadas a pagar, totais a pagar e em aberto, tabela das faturas (filtro por cartão) e o painel com totais, pagamento (parcial ou o que falta), datas reais e as compras do período. Testado: 236 testes unitários, Bruno completo na dev API (141 requests, 290 testes) e no navegador (geração com compras antigas, totais com estorno, pagamento parcial e total, data fora de ordem com erro traduzido, ajuste que move a compra para a próxima fatura, pago a mais); as imagens Docker da API e do front compilam.

### 24. `feat/installment`
Compras parceladas ("4 de 6"): uma compra gera as parcelas nas faturas seguintes; lista de parcelados com valor total, parcela atual e quanto falta (a tabela "Parcelado" da planilha).
- [x] `feat: installment entity created and added to appdbcontext`
- [x] `feat: installment dtos created`
- [x] `feat: migration installment`
- [x] `feat: installment repository created`
- [x] `feat: installment service implemented`
- [x] `feat: installment controller implemented`
- [x] `feat: bruno files for installment implemented`
- [x] `feat: installment purchase in the transaction panel`
- [x] `feat: installments page with total, current and remaining`
- [x] `misc: roadmap updated`

> Feito: `Installment` (migration `AddInstallmentEntity`): a compra guarda conta, categoria, descrição, valor total, número de parcelas (2 a 72, check no banco) e data da compra; cada parcela é uma **despesa** comum da conta com `InstallmentId` e `InstallmentNumber` (os dois juntos ou nenhum, check no banco), que some junto com a compra. As parcelas são iguais, os centavos que sobram ficam na primeira (100,00 em 3 = 33,34 + 33,33 + 33,33), e caem uma por mês a partir da data da compra (dia 31 cai no último dia dos meses curtos, sem escorregar), então no cartão cada uma entra na fatura seguinte e já soma no total da fatura do 23, no mês e nos saldos. `api/Installment`: cria (conta e categoria com as mesmas regras de despesa; menos de um centavo por parcela → 400), lista (as que ainda correm primeiro), busca, `PUT` refaz todas as parcelas e exclui com as parcelas. A resposta traz o valor da parcela, a última data, a **parcela atual** (as com data até hoje, em Brasília), quanto já foi e **quanto falta**, e a lista das parcelas. Uma parcela não é alterada nem excluída como despesa avulsa (409, "altere pela compra"); a despesa e a lista unificada dizem qual parcela é (`installmentNumber`/`installmentCount`). Tela Lançamentos: botão Parcelar (valor total, parcelas com "6x de 166,66", categoria, conta, data da compra e o aviso de quando cai a última); as parcelas aparecem com "2 de 6" e clicar numa abre a compra, com a parcela destacada; a edição em lote pula as parcelas. Tela Parcelados (menu principal): falta pagar e quanto as parcelas pesam por mês, a tabela das compras com parcela atual, valor da parcela, total e o que falta, e o mesmo painel para criar, alterar ou excluir. Testado: 251 testes unitários, Bruno completo na dev API (156 requests, 321 testes) e no navegador (criar 1.000,00 em 6x com a data no mês passado → "2 de 6", abrir pela linha, mudar para 4x, compra terminada no fim da lista, excluir); as imagens Docker da API e do front compilam.

### 25. `feat/recurring-expense`
Despesas fixas e assinaturas (Spotify, Vivo, Faculdade, Remédio, Psicóloga, Academia, Casa): valor padrão, dia do mês e conta/forma de pagamento; os lançamentos do mês são gerados automaticamente e podem ser ajustados; lista com total mensal (a tabela "Assinatura").
- [x] `feat: recurring expense entity created and added to appdbcontext`
- [x] `feat: recurring expense dtos created`
- [x] `feat: migration recurring expense`
- [x] `feat: recurring expense repository created`
- [x] `feat: recurring expense service implemented`
- [x] `feat: recurring expense controller implemented`
- [x] `feat: bruno files for recurring expense implemented`
- [x] `feat: recurring expenses page with monthly total`
- [x] `misc: roadmap updated`

> Feito: `RecurringExpense` (migration `AddRecurringExpenseEntity`) com descrição, valor padrão (maior que zero), dia do mês (1 a 31, check no banco; 31 cai no último dia de meses curtos), conta ou cartão (como é paga), categoria de despesa opcional, mês de início e de fim opcional. Todo mês vira uma **despesa** comum da conta, ligada por `Expense.RecurringExpenseId` (SetNull: excluir a despesa fixa mantém o que ela lançou), que se ajusta e exclui como qualquer outra; no cartão entra na fatura do 23. `POST /api/RecurringExpense/generate` lança tudo o que falta até o mês atual (horário de Brasília) e guarda `LastGeneratedMonth`: chamar de novo não cria nada e lançamento excluído não volta; roda numa transação com trava por usuário e índice único em `Expense(RecurringExpenseId, Date)`, como as receitas fixas. Mudar a despesa fixa vale para os meses ainda não lançados; o que já foi lançado fica como está. `api/RecurringExpense`: cria, lista (pelo dia do mês), busca, altera e exclui; a resposta diz se ainda está ativa. Tela Cadastros › Despesas fixas: total do mês e quantas entram nele, lista pelo dia com conta e categoria (encerradas em cinza) e editor no painel lateral. O app chama o `generate` ao abrir e depois de salvar, e atualiza lançamentos, resumos, saldos e faturas. Testado: 269 testes unitários, Bruno completo na dev API (173 requests, 355 testes) e no navegador (abrir o app lançou os meses que faltavam, criar pelo formulário lançou novembro e dezembro na hora, mudar o valor não mexeu nos meses lançados, excluir manteve os lançamentos); as imagens Docker da API e do front compilam.

### 26. `feat/recurring-income`
Receitas fixas (ex.: salário líquido todo mês) geradas automaticamente, como as despesas recorrentes.
- [x] `feat: recurring income entity created and added to appdbcontext`
- [x] `feat: recurring income dtos created`
- [x] `feat: migration recurring income`
- [x] `feat: recurring income repository created`
- [x] `feat: recurring income service implemented`
- [x] `feat: monthly generation of incomes and payslips from recurring incomes`
- [x] `feat: recurring income controller implemented`
- [x] `feat: bruno files for recurring income implemented`
- [x] `feat: recurring incomes page with monthly total`
- [x] `feat: recurring incomes generated when the app opens`

> Feito: `RecurringIncome` (migrations `AddRecurringIncomeEntity` e `AddRecurringIncomeGenerationIndex`) com descrição, dia do mês (31 cai no último dia de meses curtos), conta, categoria, mês de início e de fim opcional. Comum: tem valor e gera uma `Income` no dia, ligada por `Income.RecurringIncomeId` (SetNull: excluir a receita fixa mantém o que ela lançou). De salário: sem valor (a estimativa é o líquido do salário), uma por salário (409), não cai em conta de pessoa; gera o **holerite** do mês pela sugestão de `/api/Payslip/draft` (o líquido dele vira a receita), pago no dia escolhido com a mesma distância de mês do holerite anterior; o primeiro, sem anterior, leva a diferença bruto − líquido do salário numa linha "Descontos". Pula meses fora do período do salário ou que já têm holerite. `POST /api/RecurringIncome/generate` gera tudo o que falta até o mês atual (horário de Brasília, não UTC) e guarda `LastGeneratedMonth`: chamar de novo não cria nada e lançamento excluído não volta. Roda numa transação com trava por usuário (`pg_advisory_xact_lock`) e índice único em `Income(RecurringIncomeId, Date)`: três chamadas ao mesmo tempo geraram uma vez só. O mês atual entra inteiro já no dia 1 (data futura até o dia chegar). Tela Cadastros › Receitas fixas: total esperado no mês, lista pelo dia e editor no painel lateral (Valor fixo | Salário). O app chama o `generate` ao abrir e depois de salvar uma receita fixa, e atualiza lançamentos, resumos, saldos e holerites. Testado: 168 testes unitários, Bruno completo na dev API (99 requests, 210 testes) e no navegador.

### 27. `feat/category-hierarchy`
Totais agregados pela categoria pai (ex.: Saúde = Remédio + Unimed + Psicóloga). Os grupos de um nível em si entraram antes, na F4b.
- [x] `feat: group totals added to the monthly summary`
- [x] `feat: group totals by month in the yearly summary`
- [x] `fix: bruno summary requests updated`
- [x] `feat: month page uses the group totals from the api`
- [x] `feat: year page with spending by category group`
- [x] `misc: roadmap updated`

> Feito: sem migration (os grupos são a `ParentId` da F4b). `GET /api/Summary/monthly` passou a trazer `expenseGroups` e `incomeGroups`: cada grupo com o gasto direto nele mais o das subcategorias (Saúde = Remédio + Unimed + Psicóloga), a quantidade, a cor do grupo e as linhas que somam o total (o próprio grupo, quando houve gasto direto nele, e cada subcategoria), o maior primeiro; categoria sem subcategorias é um grupo dela mesma e "sem categoria" é um grupo à parte. Somam o mesmo que `expenseCategories` (compra mista pelos itens, antes do desconto de pessoas), que continua na resposta. `GET /api/Summary/yearly` ganhou `expenseGroups` com o total e os 12 meses de cada grupo e de cada linha dele. Tela do Mês: "Para onde foi" usa os grupos da API em vez de somar no navegador (mesma aparência). Tela do Ano: nova tabela Por categoria, um grupo por linha com os 12 meses, total e média (pelos meses que já passaram), o mês em andamento destacado, clicar no grupo abre as subcategorias e "direto no grupo", e o nome fica parado ao rolar para o lado. Testado: 271 testes unitários, Bruno completo na dev API (173 requests, 358 testes) e no navegador (Saúde com Remédio, Psicóloga e gasto direto: 295,00 em dezembro no Mês e 260,00 / 295,00 em novembro e dezembro no Ano, total 555,00 e média 46,25); as imagens Docker da API e do front compilam.

---

## Fase 3 — Demais necessidades da planilha

### 28. `feat/refunds`
Estornos e reembolsos vinculados à despesa original (ex.: "Estorno da Amazon", "reembolso PIX crédito"): abatem do total sem precisar de valor negativo.
- [x] `feat: refund link to the original expense added to income and appdbcontext`
- [x] `feat: refund dtos created`
- [x] `feat: migration refund`
- [x] `feat: refunds deduct from expenses in the summaries`
- [x] `feat: refund endpoint implemented`
- [x] `feat: bruno files for refund implemented`
- [x] `feat: refund from the transaction panel`
- [x] `misc: roadmap updated`

> Feito: estorno é uma receita ligada à despesa (`Incomes.RefundOfExpenseId`, migration `AddRefundLink`, excluir a despesa leva os estornos junto). Não conta como receita: nos resumos do mês, das pessoas e do ano abate a despesa na categoria dela (compra mista dividida pelos itens na proporção), no mês em que o dinheiro voltou; saldo da conta e fatura do cartão contam o estorno sozinhos. `api/Refund`: `POST` só com `expenseId` estorna o que falta, hoje, na conta da despesa (valor, data, conta e descrição opcionais; padrão "Estorno: <descrição>"), `GET ?expenseId=`, `GET/PUT/DELETE {id}`. Regras: no máximo o que falta estornar, nunca antes da data da despesa, parcela não tem estorno (altera-se a compra), despesa estornada por inteiro → 409; a despesa não pode baixar abaixo do já estornado e o estorno não muda pela tela de receita (409). Despesa e lista unificada trazem `refundedAmount`; receita e lista trazem `refundOfExpenseId`. Front: botão Estornar no painel da despesa (valor, conta e data já preenchidos), tags "estorno" / "estorno parcial" / "estornada" na lista, painel próprio do estorno (editar e excluir), edição em lote pula estornos. Testado: 289 testes unitários, Bruno completo na dev API (189 requests, 386 testes) e no navegador (despesa de 120,00, estorno de 40,00 → "estorno parcial", aumentar para 130,00 recusado, 120,00 → "estornada", excluir o estorno tira a tag); as imagens Docker da API e do front compilam.

### 29. `feat/payslip`
Holerite mensal: salário bruto, descontos (INSS, Vale VT + VR, outros) e adiantamentos (ex.: adiantamento de férias descontado nos meses seguintes); o líquido calculado vira a receita do mês. Evolui o `Salary` atual (hoje só bruto/líquido).
- [x] `feat: payslip entities and item type enum created and added to appdbcontext`
- [x] `feat: payslip dtos created`
- [x] `feat: migration payslip`
- [x] `feat: payslip repository created`
- [x] `feat: payslip service implemented`
- [x] `fix: salary delete returns 409 when it has payslips and payslip incomes are edited only through it`
- [x] `feat: payslip controller implemented`
- [x] `feat: bruno files for payslip implemented`
- [x] `feat: payslips panel on salary page with month list`
- [x] `feat: payslip editor with deductions, advances and computed net`

> Executado antes do resto da Fase 2 (ver Próximas implementações).
>
> Feito: o `Salary` continua sendo o contrato; o `Payslip` é o holerite de um mês dele (um por salário e mês, migration `AddPayslipEntity`), com o bruto, o dia do pagamento, a conta e a categoria, e as linhas (`PayslipItem`) de quatro tipos: `Earning` (hora extra, 1/3 de férias), `Deduction` (INSS, VT + VR), `Advance` (adiantamento, com em quantos meses será descontado) e `AdvanceRepayment` (a parcela descontada num mês seguinte, ligada ao adiantamento, que mostra quanto já foi descontado e quanto falta). Líquido = bruto + proventos + adiantamentos − descontos − parcelas; precisa ser maior que zero. Criar ou editar o holerite cria ou atualiza a receita do mês (valor = líquido, data = dia do pagamento, descrição "<nome do salário> 12/2026"); excluir tira a receita junto, então os resumos já saem certos sem mudança neles. A receita de um holerite só muda por ele (editar ou excluir em Lançamentos → 409 explicando); salário com holerites não exclui (409); adiantamento já descontado não sai, não fica abaixo do descontado e prende o mês do holerite. `GET /api/Payslip/draft?salaryId&year&month` sugere o mês: bruto do salário, conta, categoria, dia do pagamento e descontos copiados do holerite anterior, mais a próxima parcela de cada adiantamento em aberto. Na tela Salário: painel Holerites por ano e o editor no painel lateral (Novo holerite já abre no mês seguinte com a sugestão; linhas com tipo, descrição e valor; a conta do líquido ao vivo). Testado na dev API com curl (o mesmo roteiro do Bruno) e no navegador; a CLI do Bruno não pôde ser baixada nesta sessão.

### 30. `feat/contacts`
Pessoas com quem você divide gastos (ex.: Mãe, Vó, amigos): despesas pagas por você para outra pessoa (a receber) ou por outra pessoa para você (a pagar), saldo por pessoa e quitação. Atende os comentários do tipo "Mãe: +remédio −pão" e os reembolsos (Unimed).
- [x] `feat: pix key added to account and appdbcontext`
- [x] `feat: migration pix key`
- [x] `feat: pix key in the account endpoints`
- [x] `feat: transfers to and from people allowed as settlements`
- [x] `feat: settlements and pending balance added to the people summary`
- [x] `feat: bruno files for contacts implemented`
- [x] `feat: register pix from the people page`
- [x] `misc: roadmap updated`

> Feito: a pessoa continua sendo uma conta do tipo Pessoa (F11): despesa na conta dela = ela pagou por você, receita = você pagou por ela, e o reembolso (Unimed) já é o estorno do 28. A quitação é uma transferência entre a sua conta e a dela (o pix): a transferência passou a aceitar uma conta de pessoa de um lado (entre duas pessoas não), não conta como receita nem despesa e zera o pendente; o saldo da conta da pessoa é o contrário do que está pendente com ela. Chave pix na conta (migration `AddAccountPixKey`, `pixKey` em `api/Account`; vazio tira). `GET /api/Summary/people` ganhou por pessoa `settled` (pix do mês: enviados − recebidos), `carriedOver` (o que ficou pendente de meses anteriores), `pending` (= de antes + do mês − pix) e `pixKey`, e `totalPending`; a lista vem pelo maior pendente. Tela Pessoas: colunas Pix no mês e Pendente (com "de antes"), chave pix no cadastro, no painel o pendente, copiar a chave e Registrar pix (você enviou / ela enviou, valor do pendente, conta e data); o extrato do mês fecha com do mês, de meses anteriores, pix e o pendente, também no Copiar resumo. Tela do Mês: Acertos com pessoas e Por conta usam o pendente. Transferir passou a listar as pessoas. Testado: 296 testes unitários, Bruno completo na dev API (197 requests, 401 testes) e no navegador (80,00 de novembro + 50,00 de dezembro = 130,00; pix de 100,00 → pendente 30,00 nas Pessoas e no Mês, Saiu continua 50,00); as imagens Docker da API e do front compilam.

### 31. `feat/savings-goals`
Cofrinhos com meta (ex.: Porta, Presentes): alimentados por transferências, com progresso até a meta. Depende de 21.
- [x] `feat: savings goal entity and appdbcontext`
- [x] `feat: savings goal dtos created`
- [x] `feat: migration savings goal`
- [x] `feat: savings goal endpoint implemented`
- [x] `feat: bruno files for savings goal implemented`
- [x] `feat: savings goals page`
- [x] `misc: roadmap updated`

> Feito: o cofrinho é a meta de uma conta do tipo Conta ou Dinheiro, guardada à parte como as configurações do cartão (`SavingsGoal`, chave = a conta, migration `AddSavingsGoalEntity`, meta > 0 também no banco; sai junto com a conta). O dinheiro é o saldo da conta, alimentado por transferências. `api/SavingsGoal`: `GET` (todas, por nome), `GET/PUT/DELETE {accountId}` (PUT cria ou troca a meta e o prazo opcional; tirar a meta mantém a conta e o dinheiro). A resposta traz saldo, quanto falta, progresso em % (passa de 100), se chegou, quanto foi guardado no mês (transferências que entraram − saíram) e, com prazo, os meses que faltam (contando este) e quanto guardar por mês. Regras: só conta do tipo Conta ou Dinheiro (400), prazo novo não pode ser num mês que já passou (um prazo antigo fica), conta com meta não vira cartão nem pessoa (409). Tela Cofrinhos (menu, depois de Parcelados): tabela com progresso, guardado, meta e quanto por mês; painel com o resumo, Guardar (transferência de uma conta sua, já com o valor do mês), mudar a meta e o prazo, e tirar a meta; Novo cofrinho cria a conta (com o que já está guardado) ou usa uma conta que já existe. Testado: 308 testes unitários, Bruno completo na dev API (209 requests, 419 testes) e no navegador (Porta: 500,00 de 4.000,00 até fevereiro → 12,5% e 1.166,67 por mês; guardar 1.166,67 → 41,7% e 777,78 por mês; meta de 1.500,00 → chegou, 111,1%; tirar a meta); as imagens Docker da API e do front compilam.

### 32. `feat/projection`
Projeção dos próximos meses (as abas futuras / "Molde"): salário + recorrências + parcelas futuras → sobra prevista por mês. Só projeção: não substitui uma aba "Molde" (o ano novo já funciona sozinho).
- [x] `feat: projection dtos created`
- [x] `feat: projection service implemented`
- [x] `feat: projection endpoint added to summary controller`
- [x] `feat: bruno files for projection implemented`
- [x] `feat: projection on the year page`
- [x] `misc: roadmap updated`

> Feito: sem migration, nada é gravado. `GET /api/Summary/projection?months=6` (1 a 24, padrão 6) → os meses depois do atual (horário de Brasília), cada um com o que **já está lançado** nele (parcelas, contas com data futura; mesmas regras do resumo mensal, com estornos e pessoas) mais o que ainda vai entrar: **despesas fixas** e **receitas fixas** ainda não geradas para o mês, dentro do período de cada uma (receita fixa em conta de pessoa abate as despesas, como no resumo) e o **salário**: líquido previsto = bruto do salário − os descontos do último holerite (proventos como hora extra e 1/3 de férias não se repetem; antes do primeiro holerite vale o líquido do salário), menos a parcela do mês de cada adiantamento em aberto (as parcelas vão sendo simuladas mês a mês, com o mesmo arredondamento da sugestão de holerite). Mês que já tem holerite não soma o salário de novo (a receita dele já está lançada); salário encerrado para de entrar. Cada mês traz entrou, saiu, sobra, o **acumulado** (as sobras somadas desde o primeiro mês) e as partes (`registeredIncome/Expense`, `recurringIncome/Expense`, `salary`); `totalRemaining` = a sobra prevista no período. Tela do Ano (só no ano atual): painel Próximos meses, 6 ou 12 meses, com salário, outras entradas, já lançado, fixas, sobra e acumulado por mês (o mês de outro ano leva o ano no nome), total no rodapé, e clicar abre a tela do Mês. Testado: 314 testes unitários, Bruno completo na dev API (214 requests, 431 testes) e no navegador (aluguel fixo de 1.500,00 a partir de janeiro, freela de 4.200,00 de janeiro a abril e uma passagem de 800,00 em fevereiro → +2.700,00, +1.900,00, +2.700,00, +2.700,00, −1.500,00, −1.500,00, total +7.000,00; em 12 meses −2.000,00; outro ano sem o painel); as imagens Docker da API e do front compilam.

### 33. `feat/import`
Importação por planilha modelo: uma página com o template para baixar; a pessoa preenche e envia, e o app mostra a tabela de como cada linha vai entrar antes de importar. Conta ou categoria escrita de um jeito que o app não conhece vira sugestão de alias (criando o alias, o resto do mapeamento das categorias sai sozinho). Não é para trazer o histórico 2024–2026: serve para lançar em lote.
- [x] `feat: import dtos created`
- [x] `feat: import preview service implemented`
- [x] `feat: import endpoint implemented`
- [x] `feat: bruno files for import implemented`
- [x] `feat: import page`
- [x] `misc: roadmap updated`

> Feito: sem migration. Modelo em **.xlsx e .csv** e envio nos dois formatos (pacote ClosedXML, MIT, para ler e gerar o .xlsx). `GET /api/Import/template?format=xlsx|csv`: o .csv é só a linha dos títulos (Data;Tipo;Descrição;Valor;Conta;Categoria, com ";" e UTF-8 com BOM, que o Excel em português abre em colunas); o .xlsx tem a aba Lançamentos (títulos, formato de data e de dinheiro, listas de Tipo, Conta e Categoria que ainda aceitam outro texto, como um apelido), Como preencher (as regras e um exemplo com as contas e categorias do usuário) e Nomes (as contas e as categorias com tipo, grupo e apelidos). `POST /api/Import/preview` (multipart, campo `file`, até 2 MB e 1000 linhas) não salva nada: lê .csv (";", "," ou tab; UTF-8 ou o Latin-1 do Excel; aspas) ou .xlsx (primeira aba; datas e números das células), com as colunas em qualquer ordem (Data, Valor e Conta obrigatórias; faltando → 400 dizendo quais); entende 31/12/2026, 31/12/26, 2026-12-31, 1.234,56, 1234.56, R$ 32,50; Tipo vazio = despesa. Conta pelo nome e categoria pelo nome ou apelido, do tipo da linha, sem ligar para maiúsculas, acentos e espaços. Cada linha volta com data, tipo, valor, os ids achados e os erros (sem data, data inválida, sem valor, valor inválido, tipo inválido, sem conta, categoria do outro tipo, descrição longa); nomes que o app não conhece vêm uma vez cada, com quantas linhas e a sugestão mais parecida (um contém o outro, mesmo começo como "mercadinho" → Mercado, ou poucas letras de diferença). `POST /api/Import` salva as linhas como despesas e receitas comuns, todas ou nenhuma (um único SaveChanges; linha inválida → 400 com o número dela). Tela Importar (menu, depois de Cofrinhos): baixar o modelo nos dois formatos, arrastar ou escolher o arquivo, os nomes desconhecidos com a sugestão já escolhida (conta: qual usar nesta importação; categoria: qual usar, ou sem categoria, e "Guardar como apelido" marcado), a prévia com prontos, com erro e esperando um nome, os totais e a situação de cada linha; importar leva só as prontas, salva os apelidos antes e atualiza lançamentos, resumos e saldos. Testado: 359 testes unitários, Bruno completo na dev API (222 requests, 445 testes, com upload multipart) e no navegador (CSV com 5 linhas: "mkt" e "PICPAY" acharam Mercado e Picpay, "Pic pay" e "Mercadinho" vieram com a sugestão certa, 31/02 com erro; importar criou 3 despesas de 122,20 e 1 receita de 1.500,00 e o apelido "mercadinho" em Mercado; o .xlsx baixado da API e preenchido leu as datas e 1.234,56; arquivo sem colunas e .png com mensagem traduzida); as imagens Docker da API e do front compilam.

---

## Necessidades da planilha → onde são atendidas

| Na planilha | Onde |
|---|---|
| Cada compra (somadas nas fórmulas de Nubank / Picpay) | ✅ Despesas com conta, categoria e descrição |
| Coluna "Extra" e comentários do mês | ✅ Despesas com categoria e descrição; conta da Mãe em F3/F11 |
| Compra mista (Monster + pão de queijo) | F8 (itens do lançamento) |
| Receitas "Adicional" (Cartão, Dinheiro) | ✅ Receitas com categoria |
| Salário bruto / líquido | ✅ Salary + holerite (29) |
| "Restante" do mês | 18 (F10) + tela Mês (F12) |
| Aba do ano (linha por mês) | 19 (F13) + tela Ano (F14) |
| Total da fatura Nubank / Picpay (por ciclo de fechamento) | 22, 23 |
| Tabela "Parcelado" | 24 |
| Tabela "Assinatura" e "Casa" | 25 |
| Salário entrando todo mês | ✅ Receitas fixas (26) |
| Estornos e reembolsos (valores negativos) | 28 |
| INSS, Vale (VT + VR), adiantamento de férias | ✅ Holerite (29) |
| "Mãe: +remédio −pão", Unimed | Pessoas mínima (F11, F15); registrar o pix em 21/30 |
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

### `fix/jwt-unique-id`
- [x] `fix: access token gets a unique id (jti)`

### `feat/db-backup-script`
- [x] `feat: database backup script with rclone upload and weekly schedule`

### `feat/db-backup-git`
- [x] `feat: backup script pushes dumps to a private git repository`

### `fix/backup-hidden-window`
- [x] `fix: backup task runs without a console window`

> `scripts/backup-db.ps1`: dump do banco do Docker (`pg_dump`) num repositório git privado (`C:devprojectsinance-backups`, commit + push), uma vez por semana (agendado de hora em hora, só faz quando o último tem mais de 7 dias e o Docker está ligado). `scripts/register-backup-task.ps1` cria a tarefa no Agendador. O rclone + Google Drive foi trocado pelo git: o client compartilhado do rclone está sendo desativado e um client próprio exigiria publicar o app no Google (branding, domínio). Junto: banco `finance_dev` separado para a dev API e o Bruno; o `finance_db` (Docker, :3000) ficou só com os dados reais, recriado vazio em 06/12/2026.

> Achado no teste de fim de fase: login e refresh no mesmo segundo geravam o mesmo access token.

## Dependências

- 3 (handler de erros) antes de 4 e 10, que usam `ConflictException`
- 11 e 12 antes de 13 e 14
- 15 depende de 10 e 14
- Frontend: F3 e F4 antes de F6; F7 e F8 antes de F9; 18, F8 e F11 antes de F12; 19 antes de F14; F16 antes de F17
- 18 usa os itens (F8) e a regra das contas do tipo Pessoa (F11)
- 21 antes de 23 (pagamento da fatura) e de 31
- 22 → 23 → 24 (parcelas caem nas faturas)
- 24, 25 e 26 antes de 32
- O resto pode trocar de lugar
