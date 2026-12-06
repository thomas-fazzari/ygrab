import { Button as KobalteButton } from "@kobalte/core/button";
import type { JSX } from "@solidjs/web";
import type { ParentProps } from "solid-js";

import styles from "./Button.module.css";

type ButtonProps = ParentProps<{
  readonly type?: "button" | "submit";
  readonly danger?: boolean;
  /** Draws the button as label text in the helper color, for an action inside a card. */
  readonly quiet?: boolean;
  readonly disabled?: boolean;
  readonly onClick?: JSX.EventHandler<HTMLButtonElement, MouseEvent>;
}>;

export function Button(props: ButtonProps) {
  return (
    <KobalteButton
      class={styles.button}
      data-danger={props.danger}
      data-quiet={props.quiet}
      disabled={props.disabled}
      type={props.type ?? "button"}
      onClick={(event) => props.onClick?.(event)}
    >
      {props.children}
    </KobalteButton>
  );
}
