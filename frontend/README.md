# Finance · frontend

React + Vite + TypeScript, with React Aria Components (headless) and our own visual identity (design tokens in `src/styles/tokens.css`).

## Running

The API must be running (see the root README) on `http://localhost:5285`.

```bash
npm install
npm run dev
```

App: http://localhost:5173 (already allowed in the API's CORS).

## Scripts

| Script                            | What it does                                                                       |
| --------------------------------- | ---------------------------------------------------------------------------------- |
| `npm run dev`                     | Development server                                                                 |
| `npm run build`                   | Type-check and production build                                                    |
| `npm run lint`                    | oxlint                                                                             |
| `npm run format` / `format:check` | Prettier                                                                           |
| `npm run gen:api`                 | Regenerates `src/lib/api/schema.d.ts` from the API's Swagger (API must be running) |

`gen:api` runs `openapi-typescript` through `npx` with its own TypeScript 5, because the generator doesn't support the project's TypeScript 7 yet. Run it whenever the API's DTOs change and commit the generated file.

## Structure

```text
src/
├── app/          router and layout
├── components/   shared components (sidebar, page header…)
├── features/     one folder per page (month, transactions, year, accounts…)
├── lib/api/      typed API client, generated types, query client
├── styles/       design tokens and global styles
└── theme/        light/dark theme and accent color
```

Visual reference: the local mockups in `frontend/mockups/` (not versioned).
