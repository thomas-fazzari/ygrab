import { AlertDialog } from "@kobalte/core/alert-dialog";

import type { Job } from "@/shared/api/schemas.ts";
import { nameOf } from "./jobNames.ts";
import { Button } from "@/shared/ui/Button/Button.tsx";
import styles from "./RemoveDialog.module.css";
import { removalDetail } from "./jobView.ts";

interface RemoveDialogProps {
  readonly job: Job;
  readonly open: boolean;
  readonly onOpenChange: (open: boolean) => void;
  readonly onConfirm: () => void;
}

/** Asks before removing a job that holds files. */
export function RemoveDialog(props: RemoveDialogProps) {
  let opener: Element | null = null;
  return (
    <AlertDialog open={props.open} onOpenChange={props.onOpenChange}>
      <AlertDialog.Portal>
        <AlertDialog.Overlay class={styles.overlay} />
        <AlertDialog.Content
          class={styles.dialog}
          onOpenAutoFocus={() => {
            opener = document.activeElement;
          }}
          onCloseAutoFocus={() => {
            if (opener instanceof HTMLElement && opener.isConnected) {
              opener.focus();
            }
          }}
          onPointerDownOutside={(event) => {
            event.preventDefault();
          }}
        >
          <AlertDialog.Title class={styles.title}>Remove {nameOf(props.job)}?</AlertDialog.Title>
          <AlertDialog.Description class={styles.detail}>
            {removalDetail(props.job)}
          </AlertDialog.Description>
          <div class={styles.buttons}>
            <Button
              onClick={() => {
                props.onOpenChange(false);
              }}
            >
              Cancel
            </Button>
            <Button
              variant="danger"
              onClick={() => {
                props.onConfirm();
                props.onOpenChange(false);
              }}
            >
              Remove
            </Button>
          </div>
        </AlertDialog.Content>
      </AlertDialog.Portal>
    </AlertDialog>
  );
}
