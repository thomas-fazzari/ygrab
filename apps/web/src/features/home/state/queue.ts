import { action, createOptimistic } from "solid-js";

import { endCooldown, moveJob } from "@/shared/api/client.ts";
import { failureOf } from "@/shared/api/failures.ts";
import type { JobId } from "@/shared/api/schemas.ts";
import { notifyError } from "@/shared/notifications.ts";

export async function move(id: JobId, before: JobId | null) {
  const failure = failureOf(await moveJob(id, before));
  if (failure !== null) {
    notifyError("Cannot move the job", failure);
  }
}

export function createResume() {
  const [sending, setSending] = createOptimistic(false);
  const resume = action(async function* () {
    setSending(true);
    const result = await endCooldown();
    yield;
    const failure = failureOf(result);
    if (failure !== null) {
      notifyError("Cannot resume the jobs", failure);
    }
  });
  return { sending, resume };
}
