import { dynamic } from "@solidjs/web";
import { createEffect, createMemo, createProjection, Errored, Show } from "solid-js";
import type { Component, ParentProps } from "solid-js";

import { NotFoundPage } from "@/app/NotFoundPage.tsx";
import { DIAGNOSTICS_ROUTE, DiagnosticsPage } from "@/features/diagnostics/ui/DiagnosticsPage.tsx";
import { HomePage } from "@/features/home/ui/HomePage.tsx";
import { JobsPage } from "@/features/jobs/ui/JobsPage.tsx";
import { LoginPage } from "@/features/login/ui/LoginPage.tsx";
import {
  RELEASE_NOTES_ROUTE,
  ReleaseNotesPage,
} from "@/features/release-notes/ui/ReleaseNotesPage.tsx";
import { emptyFeed, JobFeedContext, watchJobs } from "@/shared/jobs/jobFeed.ts";
import type { JobFeed } from "@/shared/jobs/jobFeed.ts";
import { noteEvent } from "@/shared/notifications.ts";
import { createRouter, RouterContext } from "@/shared/router.tsx";
import { HOME_ROUTE, JOBS_ROUTE, LOGIN_ROUTE } from "@/shared/session.ts";
import { Button } from "@/shared/ui/Button/Button.tsx";
import { PageTitle } from "@/shared/ui/PageTitle/PageTitle.tsx";
import styles from "./App.module.css";
import { Header } from "./Header.tsx";

interface Route {
  readonly page: Component;
  readonly header: boolean;
  readonly title: string | null;
}

const APP_NAME = "YGrab";

const routes = new Map<string, Route>([
  [HOME_ROUTE, { page: HomePage, header: true, title: null }],
  [LOGIN_ROUTE, { page: LoginPage, header: false, title: "Sign in" }],
  [JOBS_ROUTE, { page: JobsPage, header: true, title: "Jobs" }],
  [RELEASE_NOTES_ROUTE, { page: ReleaseNotesPage, header: true, title: "Release notes" }],
  [DIAGNOSTICS_ROUTE, { page: DiagnosticsPage, header: true, title: "Diagnostics" }],
]);

const notFound: Route = { page: NotFoundPage, header: true, title: "Page not found" };

const describe = (cause: unknown) => (cause instanceof Error ? cause.message : String(cause));

// Login page stays off the event stream
function SignedIn(props: ParentProps) {
  const feed = createProjection<JobFeed>(() => watchJobs(noteEvent), emptyFeed);
  return <JobFeedContext value={feed}>{props.children}</JobFeedContext>;
}

export function App() {
  const router = createRouter();
  const route = createMemo(() => routes.get(router.path()) ?? notFound);
  const Page = dynamic(() => route().page);
  createEffect(
    () => route().title,
    (title) => {
      document.title = title === null ? APP_NAME : `${title} · ${APP_NAME}`;
    },
  );

  return (
    <RouterContext value={router}>
      <div class={styles.column}>
        <Show when={route().header} fallback={<PageMain page={Page} />}>
          <SignedIn>
            <Header />
            <PageMain page={Page} />
          </SignedIn>
        </Show>
      </div>
    </RouterContext>
  );
}

function PageMain(props: { readonly page: Component }) {
  return (
    <main>
      <Errored
        fallback={(error, reset) => (
          <>
            <PageTitle>Something broke :(</PageTitle>
            <p class={styles.crash}>{describe(error())}</p>
            <div class={styles.retry}>
              <Button onClick={reset}>Try again</Button>
            </div>
          </>
        )}
      >
        <props.page />
      </Errored>
    </main>
  );
}
