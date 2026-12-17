import type { JSX } from "@solidjs/web";
import { createMemo, createSignal, For, Loading, Show, useContext } from "solid-js";
import ClockIcon from "~icons/solar/clock-circle-linear";

import type { Existing } from "@/features/home/state/grab.ts";
import { createResume, move } from "@/features/home/state/queue.ts";
import { GrabForm } from "@/features/home/ui/GrabForm.tsx";
import type { Job } from "@/shared/api/schemas.ts";
import { createMinuteClock, formatClock } from "@/shared/clock.ts";
import { JobFeedContext } from "@/shared/jobs/jobFeed.ts";
import { createJobCards } from "@/shared/jobs/jobCards.tsx";
import { JobList, JobListSkeleton } from "@/shared/jobs/JobList.tsx";
import type { OnMove } from "@/shared/jobs/queueDrag.tsx";
import { activeJobs, recentJobs } from "@/shared/jobs/jobView.ts";
import { nameOf } from "@/shared/jobs/jobNames.ts";
import { isFinished } from "@/shared/jobs/jobStates.ts";
import { Link } from "@/shared/router.tsx";
import { JOBS_ROUTE } from "@/shared/session.ts";
import { Button } from "@/shared/ui/Button/Button.tsx";
import { Logo } from "@/shared/ui/Logo/Logo.tsx";
import { SectionHeading } from "@/shared/ui/SectionHeading/SectionHeading.tsx";
import { SkeletonText } from "@/shared/ui/Skeleton/Skeleton.tsx";

export function HomePage() {
  const feed = useContext(JobFeedContext);
  const now = createMinuteClock();
  const [existing, setExisting] = createSignal<Existing | null>(null);

  const isExisting = (job: Job) => job.id === existing()?.id;
  const existingJobs = createMemo(() => feed.jobs.filter((job) => isExisting(job)));
  const others = createMemo(() => feed.jobs.filter((job) => !isExisting(job)));
  const active = createMemo(() => activeJobs(others()));
  const recent = createMemo(() => recentJobs(others()));
  const shown = createMemo(() => [...existingJobs(), ...active(), ...recent()]);
  const { cooldownUntil, card } = createJobCards(feed, shown, now);

  return (
    <>
      <Logo />
      <GrabForm
        onExisting={(value) => {
          setExisting(value);
        }}
      />
      <Loading fallback={<JobsSkeleton />}>
        <ExistingSection existing={existing()} jobs={existingJobs()} card={card} />
        <JobSection
          title="Active"
          count={active().length}
          aside={<ActiveStatus offline={feed.offline} cooldownUntil={cooldownUntil()} />}
          pinned={feed.offline || cooldownUntil() !== null}
          jobs={active()}
          card={card}
          onMove={(id, before) => {
            void move(id, before);
          }}
        />
        <JobSection
          title="Recent"
          aside={<Link href={JOBS_ROUTE}>All jobs</Link>}
          jobs={recent()}
          card={card}
        />
        <p class="visually-hidden" role="status">
          {feed.announcement}
        </p>
      </Loading>
    </>
  );
}

interface ExistingSectionProps {
  readonly existing: Existing | null;
  readonly jobs: readonly Job[];
  readonly card: (job: Job, movable: boolean) => JSX.Element;
}

// A finished job offers a new download, a running one has nothing to add
function ExistingSection(props: ExistingSectionProps) {
  const finished = () => props.jobs.some((job) => isFinished(job));
  const title = () => (finished() ? "Already downloaded" : "Already in the queue");
  return (
    <>
      <JobSection
        title={title()}
        aside={
          <Show when={finished()}>
            <Button
              onClick={() => {
                props.existing?.downloadAnyway();
              }}
            >
              Download anyway
            </Button>
          </Show>
        }
        jobs={props.jobs}
        card={props.card}
      />
      <p class="visually-hidden" role="status">
        <For each={props.jobs}>
          {(job) => (
            <>
              {title()}: {nameOf(job)}
            </>
          )}
        </For>
      </p>
    </>
  );
}

function JobsSkeleton() {
  return (
    <section>
      <SectionHeading title={<SkeletonText chars={6} />} />
      <JobListSkeleton />
    </section>
  );
}

interface JobSectionProps {
  readonly title: string;
  readonly count?: number;
  readonly aside?: JSX.Element;
  // Shows the section without jobs, for a status in its aside
  readonly pinned?: boolean;
  readonly jobs: readonly Job[];
  readonly card: (job: Job, movable: boolean) => JSX.Element;
  readonly onMove?: OnMove;
}

// Hidden rather than unmounted while empty, so the first card to come in animates
function JobSection(props: JobSectionProps) {
  return (
    <section hidden={props.jobs.length === 0 && props.pinned !== true}>
      <SectionHeading title={props.title} detail={props.count} aside={props.aside} />
      <JobList jobs={props.jobs} card={props.card} onMove={props.onMove} />
    </section>
  );
}

interface ActiveStatusProps {
  readonly offline: boolean;
  readonly cooldownUntil: string | null;
}

function ActiveStatus(props: ActiveStatusProps) {
  return (
    <Show when={!props.offline} fallback="offline">
      <Show when={props.cooldownUntil}>
        {(until) => (
          <>
            <ClockIcon />
            YouTube limit, paused until {formatClock(until())}
            <ResumeButton />
          </>
        )}
      </Show>
    </Show>
  );
}

function ResumeButton() {
  const { sending, resume } = createResume();
  return (
    <Button
      variant="quiet"
      disabled={sending()}
      onClick={() => {
        void resume();
      }}
    >
      Resume now
    </Button>
  );
}
