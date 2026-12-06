import { createSignal, onSettled, Show } from "solid-js";
import ArrowIcon from "~icons/solar/arrow-right-linear";
import ClipboardIcon from "~icons/solar/clipboard-linear";
import LinkIcon from "~icons/solar/link-minimalistic-2-linear";
import LoaderIcon from "~icons/solar/loader-linear";

import { createChoices, createGrab } from "@/features/home/state/grab.ts";
import type { ExistingListener } from "@/features/home/state/grab.ts";
import { JOB_MODES, VIDEO_QUALITIES } from "@/shared/api/schemas.ts";
import type { JobMode, VideoQuality } from "@/shared/api/schemas.ts";
import { isYouTubeMusicLink } from "@/shared/jobs/jobNames.ts";
import { MODE_LABELS, QUALITY_LABELS } from "@/shared/jobs/jobView.ts";
import { notifyError } from "@/shared/notifications.ts";
import { Button } from "@/shared/ui/Button/Button.tsx";
import { ChoiceChips, ChoiceSelect } from "@/shared/ui/Choices/Choices.tsx";
import { Field } from "@/shared/ui/Field/Field.tsx";
import { IconButton } from "@/shared/ui/IconControl/IconControl.tsx";
import { IconSwap } from "@/shared/ui/IconSwap/IconSwap.tsx";
import styles from "./GrabForm.module.css";

// A paste in one of these stays there
const PASTE_TARGETS =
  "input:not([type=radio], [type=checkbox], [type=button], [type=submit]), textarea, [contenteditable]:not([contenteditable=false]), [role=alertdialog], [role=dialog], [role=listbox]";

const PLACEHOLDERS: Readonly<Record<JobMode, string>> = {
  audio: "paste a YouTube Music link",
  video: "paste a YouTube link",
};

// Only a link that becomes a music link calls `onMusicLink`, so a later choice of Video holds
function createLink(onMusicLink: () => void) {
  const [link, setLink] = createSignal("");
  const changeLink = (text: string) => {
    const becomesMusic = !isYouTubeMusicLink(link().trim()) && isYouTubeMusicLink(text.trim());
    setLink(text);
    if (becomesMusic) {
      onMusicLink();
    }
  };
  let input: HTMLInputElement | undefined;
  onSettled(() =>
    listenToPastesOutsideFields((text) => {
      changeLink(text);
      input?.focus();
    }),
  );
  const bind = (element: HTMLInputElement) => {
    input = element;
  };
  return { link, changeLink, bind };
}

export function GrabForm(props: ExistingListener) {
  const { chosenMode, setChosenMode, chosenQuality, setChosenQuality } = createChoices();
  const { link, changeLink, bind } = createLink(() => {
    setChosenMode("audio");
  });
  const { failure, sending, grab } = createGrab(props, () => {
    changeLink("");
  });

  const submit = (event: SubmitEvent) => {
    event.preventDefault();
    const trimmed = link().trim();
    if (trimmed !== "" && !sending()) {
      void grab({ link: trimmed, mode: chosenMode(), quality: chosenQuality() }, false);
    }
  };

  return (
    <form class={styles.form} novalidate onSubmit={submit}>
      <LinkField
        ref={bind}
        link={link()}
        mode={chosenMode()}
        sending={sending()}
        onInput={changeLink}
      />
      <div class={styles.options}>
        <ChoiceChips
          name="Mode"
          choices={JOB_MODES}
          labels={MODE_LABELS}
          value={chosenMode()}
          onChange={(value) => {
            setChosenMode(value);
          }}
        />
        <Show when={chosenMode() === "video"}>
          <QualityChoice
            value={chosenQuality()}
            onChange={(value) => {
              setChosenQuality(value);
            }}
          />
        </Show>
        <PasteButton onPaste={changeLink} />
      </div>
      <Failure message={failure()} />
    </form>
  );
}

function listenToPastesOutsideFields(onPaste: (text: string) => void) {
  const paste = (event: ClipboardEvent) => {
    const text = event.clipboardData?.getData("text").trim() ?? "";
    const inField = event.target instanceof Element && event.target.closest(PASTE_TARGETS) !== null;
    if (text === "" || inField) {
      return;
    }
    event.preventDefault();
    onPaste(text);
  };
  document.addEventListener("paste", paste);
  return () => {
    document.removeEventListener("paste", paste);
  };
}

interface LinkFieldProps {
  readonly ref: (element: HTMLInputElement) => void;
  readonly link: string;
  readonly mode: JobMode;
  readonly sending: boolean;
  readonly onInput: (link: string) => void;
}

function LinkField(props: LinkFieldProps) {
  return (
    <Field
      label="Link"
      icon={<LinkIcon />}
      inputmode="url"
      autocomplete="off"
      ref={props.ref}
      placeholder={PLACEHOLDERS[props.mode]}
      autofocus
      value={props.link}
      onChange={(value) => {
        props.onInput(value);
      }}
    >
      <IconButton type="submit" label="Download" main tooltipAbove disabled={props.sending}>
        <IconSwap
          swapped={props.sending}
          icon={<ArrowIcon />}
          swappedIcon={<LoaderIcon class={styles.spinner} />}
        />
      </IconButton>
    </Field>
  );
}

function Failure(props: { readonly message: string | null }) {
  return (
    <Show when={props.message}>
      {(message) => (
        <p class={styles.failure} role="alert">
          {message()}
        </p>
      )}
    </Show>
  );
}

interface QualityChoiceProps {
  readonly value: VideoQuality;
  readonly onChange: (value: VideoQuality) => void;
}

function QualityChoice(props: QualityChoiceProps) {
  const choice = { name: "Quality", choices: VIDEO_QUALITIES, labels: QUALITY_LABELS } as const;
  return (
    <>
      <ChoiceChips {...choice} class={styles.wide} value={props.value} onChange={props.onChange} />
      <ChoiceSelect
        {...choice}
        class={styles.narrow}
        value={props.value}
        onChange={props.onChange}
      />
    </>
  );
}

const notifyPasteFailure = () => {
  notifyError("Cannot paste a link", "The browser refused to read the clipboard.");
};

// The clipboard API exists only in a secure context, such as HTTPS or localhost
function PasteButton(props: { readonly onPaste: (text: string) => void }) {
  const paste = () => {
    void navigator.clipboard.readText().then(props.onPaste, notifyPasteFailure);
  };
  return (
    <Show when={window.isSecureContext}>
      <span class={styles.paste}>
        <Button onClick={paste}>
          <ClipboardIcon />
          Paste
        </Button>
      </span>
    </Show>
  );
}
