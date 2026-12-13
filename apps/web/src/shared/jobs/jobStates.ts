import type { Job } from "@/shared/api/schemas.ts";

type JobState = Job["state"];

interface StateTraits {
  readonly phase: "queued" | "running" | "finished";
  readonly label: string;
}

export const STATE_TRAITS = {
  queued: { phase: "queued", label: "queued" },
  resolving: { phase: "running", label: "looking up" },
  downloading: { phase: "running", label: "downloading" },
  waiting: { phase: "running", label: "retrying" },
  packaging: { phase: "running", label: "finishing" },
  ready: { phase: "finished", label: "ready" },
  incomplete: { phase: "finished", label: "incomplete" },
  failed: { phase: "finished", label: "failed" },
  skipped: { phase: "finished", label: "duplicate" },
  expired: { phase: "finished", label: "expired" },
} as const satisfies Readonly<Record<JobState, StateTraits>>;

export type FinishedState = {
  [S in JobState]: (typeof STATE_TRAITS)[S]["phase"] extends "finished" ? S : never;
}[JobState];

export const isQueued = (job: Job) => STATE_TRAITS[job.state].phase === "queued";
export const isRunning = (job: Job) => STATE_TRAITS[job.state].phase === "running";
export const isFinished = (job: Job): job is Job & { readonly state: FinishedState } =>
  STATE_TRAITS[job.state].phase === "finished";
