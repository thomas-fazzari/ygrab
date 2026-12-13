import type { Job, JobMode } from "@/shared/api/schemas.ts";
import { nameOf } from "@/shared/jobs/jobNames.ts";
import { isFinished } from "@/shared/jobs/jobStates.ts";
import type { FinishedState } from "@/shared/jobs/jobStates.ts";

export const STATE_FILTERS = [
  "active",
  "ready",
  "incomplete",
  "failed",
  "skipped",
  "expired",
] as const satisfies readonly ("active" | FinishedState)[];
export type StateFilter = (typeof STATE_FILTERS)[number];

export const STATE_FILTER_LABELS: Readonly<Record<StateFilter, string>> = {
  active: "Active",
  ready: "Ready",
  incomplete: "Incomplete",
  failed: "Failed",
  skipped: "Duplicate",
  expired: "Expired",
};

export interface JobFilters {
  readonly query: string;
  readonly states: readonly StateFilter[];
  readonly modes: readonly JobMode[];
}

const stateFilterOf = (job: Job): StateFilter => (isFinished(job) ? job.state : "active");

const searchTextOf = (job: Job) =>
  [nameOf(job), job.title ?? "", job.url, ...job.artists, ...job.tracks.map((track) => track.title)]
    .join("\n")
    .toLowerCase();

const byNewest = (first: Job, second: Job) =>
  Date.parse(second.createdAt) - Date.parse(first.createdAt) || first.id.localeCompare(second.id);

export function filterJobs(jobs: readonly Job[], filters: JobFilters) {
  const needle = filters.query.trim().toLowerCase();
  const states = new Set(filters.states);
  const modes = new Set(filters.modes);
  return jobs
    .filter(
      (job) =>
        states.has(stateFilterOf(job)) && modes.has(job.mode) && searchTextOf(job).includes(needle),
    )
    .toSorted(byNewest);
}
