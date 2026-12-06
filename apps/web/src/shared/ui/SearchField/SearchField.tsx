import SearchIcon from "~icons/solar/magnifer-linear";

import { Field } from "@/shared/ui/Field/Field.tsx";
import styles from "./SearchField.module.css";

interface SearchFieldProps {
  readonly label: string;
  readonly value: string;
  readonly onInput: (value: string) => void;
}

export function SearchField(props: SearchFieldProps) {
  return (
    <div class={styles.search}>
      <Field
        small
        label={props.label}
        icon={<SearchIcon />}
        placeholder={props.label.toLowerCase()}
        value={props.value}
        onChange={(value) => {
          props.onInput(value);
        }}
      />
    </div>
  );
}
