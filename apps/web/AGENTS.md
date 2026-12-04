# Web app guidelines

`apps/web/` is a SolidJS 2 front end. Vite builds it into `apps/server/src/YGrab.Host/wwwroot`. The host serves the build and the API under `/api`.

- Tooling: bun, Vite, oxlint (type-aware, see rules in `oxlint/`), oxfmt, stylelint, knip and tsrs. Run `mise run web:check` before you report work as done. `mise run fix` formats.
- Pin exact versions in `package.json`. Commit `bun.lock`.
- Solid 2 differs from Solid 1 and from React. Read `node_modules/solid-js/skills/solid-2.0/SKILL.md` before you write reactive code. Check an API name in `node_modules/solid-js/CHEATSHEET.md` and the installed typings.
- Derive values with memos. Do not copy state into signals.
- Load async data through a memo, a projection or a derived store, and render it under `<Loading>`. Use `isPending` for an update in flight. There is no `createResource`.
- Use `createEffect(compute, apply)` only to synchronize with an external system, such as the DOM or a timer.
- Write a store through its draft setter: `setStore((draft) => { draft.x = 1; })`.
- Parse every API answer and event with a valibot schema from `src/shared/api/schemas.ts`, and derive its type with `v.InferOutput`. Add a schema before you add a call.
- Add an event to `EventNames` and `apiEventSchemas` in `src/shared/api/events.ts`, not to a new stream. The log stream of `/api/logs` is the only other stream, with `LogEventNames` and `logEventSchemas`, so that only the Diagnostics page receives the log lines.
- Layout, enforced by `ygrab/feature-boundaries`:
  - `src/app`: the shell, the routes, the not-found page and the global styles. It composes the features.
  - `src/features/<feature>`: one folder per page, such as `home` or `diagnostics`. A feature never imports another feature.
  - `src/shared`: code that several features use, such as the API client, the job feed and the notifications. It never imports `app` or a feature.
- A feature has three layers. A layer imports its own layer and the layers below it:
  - `model`: TypeScript that imports nothing from Solid. Tests cover this layer.
  - `state`: queries, actions and persisted signals built on Solid primitives.
  - `ui`: components, with a CSS module beside each one. A component reaches the API client only through `state`.
- Test `model` code with `bun test`, in a `*.test.ts` file beside the code. Run `mise run web:test`.
- Use no type assertion, `any`, non-null assertion or `unknown` parameter. Type a value where it enters the app.
- Prefer a generic helper to repeated code.
- Write JSDoc only on `shared` exports whose behavior their signature does not show. Elsewhere, add a one-line comment only for a constraint the code cannot show.
- Fix a lint error in the code. Disable a rule in `oxlint.json` only when it conflicts with Solid or the formatter, and ask first.
