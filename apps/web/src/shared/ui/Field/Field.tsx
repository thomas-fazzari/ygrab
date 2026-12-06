import { TextField } from "@kobalte/core/text-field";
import type { JSX } from "@solidjs/web";

import styles from "./Field.module.css";

interface FieldProps {
  readonly label: string;
  readonly value: string;
  readonly onChange: (value: string) => void;
  readonly icon: JSX.Element;
  readonly type?: "text" | "password";
  readonly inputmode?: "url";
  readonly placeholder?: string;
  readonly autocomplete?: "off" | "current-password";
  readonly autofocus?: boolean;
  readonly required?: boolean;
  readonly error?: string | undefined;
  readonly describedBy?: string;
  readonly ref?: (element: HTMLInputElement) => void;
  readonly small?: boolean;
  readonly children?: JSX.Element;
}

export function Field(props: FieldProps) {
  return (
    <TextField
      value={props.value}
      onChange={props.onChange}
      required={props.required === true}
      validationState={props.error === undefined ? "valid" : "invalid"}
    >
      <div class={styles.field} data-small={props.small}>
        <TextField.Label class="visually-hidden">{props.label}</TextField.Label>
        {props.icon}
        <TextField.Input
          type={props.type ?? "text"}
          inputmode={props.inputmode}
          placeholder={props.placeholder}
          autocomplete={props.autocomplete}
          autofocus={props.autofocus}
          aria-describedby={props.describedBy}
          ref={props.ref}
        />
        {props.children}
      </div>
      <TextField.ErrorMessage class={styles.error}>{props.error}</TextField.ErrorMessage>
    </TextField>
  );
}
