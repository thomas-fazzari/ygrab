import { makePersisted } from "@solid-primitives/storage";
import { createMemo, createProjection, createSignal, useContext } from "solid-js";

import { applyLogEvent, emptyLogFeed } from "@/features/diagnostics/model/logFeed.ts";
import type { LogFeed } from "@/features/diagnostics/model/logFeed.ts";
import { DEFAULT_LEVEL_FILTERS, LevelFiltersSchema } from "@/features/diagnostics/model/logText.ts";
import type { LevelFilter } from "@/features/diagnostics/model/logText.ts";
import { appFacts, queueFacts, toolFacts } from "@/features/diagnostics/model/serverFacts.ts";
import type { FactGroup } from "@/features/diagnostics/model/serverFacts.ts";
import { getStatus } from "@/shared/api/client.ts";
import { logEvents } from "@/shared/api/events.ts";
import type { LogEvent } from "@/shared/api/events.ts";
import { createMinuteClock } from "@/shared/clock.ts";
import { scan } from "@/shared/iterators.ts";
import { JobFeedContext } from "@/shared/jobs/jobFeed.ts";
import { storedAs } from "@/shared/storage.ts";

const watchLogs = () => scan<LogEvent, LogFeed>(logEvents(), emptyLogFeed, applyLogEvent);

export function createDiagnostics() {
  const jobs = useContext(JobFeedContext);
  const logs = createProjection<LogFeed>(watchLogs, emptyLogFeed);
  const status = createMemo(() => getStatus());
  const now = createMinuteClock();
  const groups = createMemo((): readonly FactGroup[] => {
    const result = status();
    return result.kind === "ok"
      ? [appFacts(result.value, now()), toolFacts(result.value), queueFacts(jobs, now())]
      : [];
  });
  return { logs, status, groups };
}

export const createLevelFilters = () =>
  makePersisted(
    createSignal<readonly LevelFilter[]>(DEFAULT_LEVEL_FILTERS, { ownedWrite: true }),
    storedAs("diagnostics.levels", LevelFiltersSchema),
  );
