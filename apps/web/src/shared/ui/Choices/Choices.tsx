import { RadioGroup } from "@kobalte/core/radio-group";
import { Select } from "@kobalte/core/select";
import { For } from "solid-js";
import ChevronIcon from "~icons/solar/alt-arrow-down-linear";

import buttonStyles from "@/shared/ui/Button/Button.module.css";
import styles from "./Choices.module.css";

interface ChoicesProps<TValue extends string> {
  /** Names the group for screen readers and its radios for the form. */
  readonly name: string;
  readonly choices: readonly TValue[];
  readonly labels: Readonly<Record<TValue, string>>;
  readonly value: TValue;
  readonly onChange: (value: TValue) => void;
  readonly class?: string | undefined;
}

/**
 * Sizes a summary to the longest text it can show, so its button keeps its width.
 *
 * The width counts characters, which holds for the monospace font of the app.
 */
export const widestOf = (texts: readonly string[]) => ({
  "--summary-width": `${Math.max(0, ...texts.map((text) => text.length))}ch`,
});

/** Renders one radio per choice, each drawn as a button. */
export function ChoiceChips<TValue extends string>(props: ChoicesProps<TValue>) {
  const choose = (value: string) => {
    const choice = props.choices.find((candidate) => candidate === value);
    if (choice !== undefined) {
      props.onChange(choice);
    }
  };
  return (
    <RadioGroup
      class={[styles.chips, props.class]}
      aria-label={props.name}
      orientation="horizontal"
      name={props.name}
      value={props.value}
      onChange={choose}
    >
      <For each={props.choices}>
        {(choice) => (
          <RadioGroup.Item class={styles.item} value={choice}>
            <RadioGroup.ItemInput />
            <RadioGroup.ItemLabel class={[buttonStyles.button, styles.chip]}>
              {props.labels[choice]}
            </RadioGroup.ItemLabel>
          </RadioGroup.Item>
        )}
      </For>
    </RadioGroup>
  );
}

/** Renders the choices as a button that opens a list, for narrow screens. */
export function ChoiceSelect<TValue extends string>(props: ChoicesProps<TValue>) {
  const choose = (choice: TValue | null) => {
    if (choice !== null) {
      props.onChange(choice);
    }
  };
  return (
    <Select<TValue>
      class={[styles.picker, props.class]}
      options={[...props.choices]}
      value={props.value}
      onChange={choose}
      disallowEmptySelection
      placement="bottom-start"
      gutter={4}
      itemComponent={(item) => (
        <Select.Item class={styles.option} item={item.item}>
          <Select.ItemLabel>{props.labels[item.item.rawValue]}</Select.ItemLabel>
        </Select.Item>
      )}
    >
      <Select.Trigger class={[buttonStyles.button, styles.trigger]} aria-label={props.name}>
        <Select.Value
          class={styles.summary}
          style={widestOf(props.choices.map((choice) => props.labels[choice]))}
        >
          {props.labels[props.value]}
        </Select.Value>
        <Select.Icon class={styles.icon}>
          <ChevronIcon />
        </Select.Icon>
      </Select.Trigger>
      <Select.Portal>
        <Select.Content class={styles.content}>
          <Select.Listbox class={styles.options} />
        </Select.Content>
      </Select.Portal>
    </Select>
  );
}
