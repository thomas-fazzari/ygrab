import { makePersisted } from "@solid-primitives/storage";
import { action, createOptimistic, createSignal } from "solid-js";

import { startJob } from "@/shared/api/client.ts";
import { failureOf, isRefusedInput, previousIdOf } from "@/shared/api/failures.ts";
import { DEFAULT_QUALITY, JobModeSchema, VideoQualitySchema } from "@/shared/api/schemas.ts";
import type { JobId, JobMode, StartJobRequest, VideoQuality } from "@/shared/api/schemas.ts";
import { notifyError } from "@/shared/notifications.ts";
import { storedAs } from "@/shared/storage.ts";

export interface Existing {
  readonly id: JobId;
  readonly downloadAnyway: () => void;
}

export interface ExistingListener {
  // Null clears the job that is shown
  readonly onExisting: (existing: Existing | null) => void;
}

type GrabRequest = Omit<StartJobRequest, "force">;

export function createChoices() {
  const [chosenMode, setChosenMode] = makePersisted(
    createSignal<JobMode>("audio", { ownedWrite: true }),
    storedAs("home.mode", JobModeSchema),
  );
  const [chosenQuality, setChosenQuality] = makePersisted(
    createSignal<VideoQuality>(DEFAULT_QUALITY, { ownedWrite: true }),
    storedAs("home.quality", VideoQualitySchema),
  );
  return { chosenMode, setChosenMode, chosenQuality, setChosenQuality };
}

export function createGrab(listener: ExistingListener, clear: () => void) {
  const [failure, setFailure] = createSignal<string | null>(null);
  const [sending, setSending] = createOptimistic(false);

  const grab = action(async function* (request: GrabRequest, force: boolean) {
    setSending(true);
    const result = await startJob({ ...request, force });
    yield;
    const previousId = previousIdOf(result);
    const downloadAnyway = () => {
      if (!sending()) {
        void grab(request, true);
      }
    };
    listener.onExisting(previousId === null ? null : { id: previousId, downloadAnyway });
    const text = previousId === null ? failureOf(result) : null;
    setFailure(text);
    if (text !== null && !isRefusedInput(result)) {
      notifyError(`Cannot download ${request.link}`, text);
    }
    if (result.kind === "ok") {
      clear();
    }
  });

  return { failure, sending, grab };
}
