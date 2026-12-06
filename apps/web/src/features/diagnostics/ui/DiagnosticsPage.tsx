import { createSignal, For, Loading, onSettled, Repeat, Show } from "solid-js";
import { match } from "ts-pattern";
import CheckIcon from "~icons/solar/check-linear";
import CopyIcon from "~icons/solar/copy-linear";
import DownloadIcon from "~icons/solar/download-minimalistic-linear";

import { reportText } from "@/features/diagnostics/model/logText.ts";
import type { FactGroup } from "@/features/diagnostics/model/serverFacts.ts";
import { createDiagnostics } from "@/features/diagnostics/state/diagnostics.ts";
import { LogSection, LogSectionSkeleton } from "@/features/diagnostics/ui/LogSection.tsx";
import { saveText } from "@/features/diagnostics/ui/saveText.ts";
import { failureOf } from "@/shared/api/failures.ts";
import { notifyError } from "@/shared/notifications.ts";
import { Button } from "@/shared/ui/Button/Button.tsx";
import { IconSwap } from "@/shared/ui/IconSwap/IconSwap.tsx";
import { PageTitle } from "@/shared/ui/PageTitle/PageTitle.tsx";
import { SectionHeading } from "@/shared/ui/SectionHeading/SectionHeading.tsx";
import { Skeleton, SkeletonText } from "@/shared/ui/Skeleton/Skeleton.tsx";
import styles from "./DiagnosticsPage.module.css";

export const DIAGNOSTICS_ROUTE = "/diagnostics";

const COPIED_MS = 2000;
const REPORT_FILE_NAME = "ygrab-report.txt";
const SERVER_TITLE = "Server";
const SKELETON_GROUPS = 3;
const SKELETON_FACTS = 4;

export function DiagnosticsPage() {
  const { logs, status, groups } = createDiagnostics();

  return (
    <>
      <PageTitle>Diagnostics</PageTitle>
      <Loading
        fallback={
          <>
            <ServerSectionSkeleton />
            <LogSectionSkeleton />
          </>
        }
      >
        <section>
          <SectionHeading
            title={SERVER_TITLE}
            aside={<ReportButton report={() => reportText(groups(), logs.lines)} />}
          />
          <Show when={failureOf(status())} fallback={<FactCards groups={groups()} />}>
            {(failure) => <p class={styles.failure}>{failure()}</p>}
          </Show>
        </section>
        <LogSection feed={logs} />
      </Loading>
    </>
  );
}

function FactCards(props: { readonly groups: readonly FactGroup[] }) {
  return (
    <div class={styles.cards}>
      <For each={props.groups}>
        {(group) => (
          <dl class={styles.card}>
            <For each={group}>
              {(fact) => (
                <div class={styles.fact}>
                  <dt>{fact.key}</dt>
                  <dd>{fact.value}</dd>
                </div>
              )}
            </For>
          </dl>
        )}
      </For>
    </div>
  );
}

function ServerSectionSkeleton() {
  return (
    <section>
      <SectionHeading title={SERVER_TITLE} />
      <Skeleton>
        <div class={styles.cards}>
          <Repeat count={SKELETON_GROUPS}>
            {() => (
              <div class={styles.card}>
                <Repeat count={SKELETON_FACTS}>
                  {() => (
                    <div class={styles.fact}>
                      <SkeletonText chars={8} />
                      <SkeletonText chars={10} />
                    </div>
                  )}
                </Repeat>
              </div>
            )}
          </Repeat>
        </div>
      </Skeleton>
    </section>
  );
}

type CopyState = "idle" | "copied" | "failed";

interface ReportButtonProps {
  readonly report: () => string;
}

// The clipboard API exists only in a secure context, such as HTTPS or localhost
function ReportButton(props: ReportButtonProps) {
  const save = () => {
    saveText(props.report(), REPORT_FILE_NAME);
  };
  return (
    <Show
      when={window.isSecureContext}
      fallback={
        <Button onClick={save}>
          <DownloadIcon />
          Save report
        </Button>
      }
    >
      <CopyReportButton report={props.report} />
    </Show>
  );
}

const copyStatusOf = (state: CopyState) =>
  match(state)
    .with("idle", () => "")
    .with("copied", () => "Report copied")
    .with("failed", () => "Cannot copy the report")
    .exhaustive();

function CopyReportButton(props: ReportButtonProps) {
  const [state, setState] = createSignal<CopyState>("idle");
  let timer: ReturnType<typeof setTimeout> | undefined;
  onSettled(() => () => {
    clearTimeout(timer);
  });
  const show = (next: CopyState) => {
    setState(next);
    clearTimeout(timer);
    timer = setTimeout(() => {
      setState("idle");
    }, COPIED_MS);
  };
  const copy = () => {
    navigator.clipboard.writeText(props.report()).then(
      () => {
        show("copied");
      },
      () => {
        show("failed");
        notifyError("Cannot copy the report", "The browser refused to write to the clipboard.");
      },
    );
  };
  return (
    <>
      <Button onClick={copy}>
        <IconSwap swapped={state() === "copied"} icon={<CopyIcon />} swappedIcon={<CheckIcon />} />
        {state() === "failed" ? "Cannot copy" : "Copy report"}
      </Button>
      <span class="visually-hidden" role="status">
        {copyStatusOf(state())}
      </span>
    </>
  );
}
