import { Select } from "@kobalte/core/select";
import ChevronIcon from "~icons/solar/alt-arrow-down-linear";
import CheckIcon from "~icons/solar/check-linear";

import buttonStyles from "@/shared/ui/Button/Button.module.css";
import choiceStyles from "@/shared/ui/Choices/Choices.module.css";
import { widestOf } from "@/shared/ui/Choices/Choices.tsx";
import styles from "./MultiSelect.module.css";

interface MultiSelectProps<TValue extends string> {
  /** Names the list for screen readers, and the summary when all or no choice is checked. */
  readonly name: string;
  readonly choices: readonly TValue[];
  readonly labels: Readonly<Record<TValue, string>>;
  readonly value: readonly TValue[];
  readonly onChange: (value: TValue[]) => void;
}

const allOf = (name: string) => `All ${name.toLowerCase()}`;
const noneOf = (name: string) => `No ${name.toLowerCase()}`;

function summaryOf<TValue extends string>(select: MultiSelectProps<TValue>) {
  const first = select.choices.find((choice) => select.value.includes(choice));
  if (first === undefined) {
    return noneOf(select.name);
  }
  if (select.value.length === select.choices.length) {
    return allOf(select.name);
  }
  const others = select.value.length - 1;
  return others === 0 ? select.labels[first] : `${select.labels[first]} +${others}`;
}

// The summaries at their longest, when every choice but one is checked
function summariesOf<TValue extends string>(select: MultiSelectProps<TValue>) {
  const most = select.choices.length - 2;
  return [
    allOf(select.name),
    noneOf(select.name),
    ...select.choices.map((choice) => `${select.labels[choice]} +${most}`),
  ];
}

/**
 * Renders a button that opens a checklist of the choices.
 *
 * The button shows `All <name>` when every choice is checked and `No <name>` when none is.
 * Otherwise it shows the first checked choice and how many others are checked, such as `Info +2`.
 */
export function MultiSelect<TValue extends string>(props: MultiSelectProps<TValue>) {
  return (
    <Select<TValue>
      class={choiceStyles.picker}
      multiple
      options={[...props.choices]}
      value={[...props.value]}
      onChange={(value) => {
        props.onChange(value);
      }}
      placeholder={noneOf(props.name)}
      placement="bottom-start"
      gutter={4}
      itemComponent={(item) => (
        <Select.Item class={[choiceStyles.option, styles.option]} item={item.item}>
          <CheckIcon class={styles.check} />
          <Select.ItemLabel>{props.labels[item.item.rawValue]}</Select.ItemLabel>
        </Select.Item>
      )}
    >
      <Select.Trigger class={[buttonStyles.button, choiceStyles.trigger]} aria-label={props.name}>
        <Select.Value class={choiceStyles.summary} style={widestOf(summariesOf(props))}>
          {summaryOf(props)}
        </Select.Value>
        <Select.Icon class={choiceStyles.icon}>
          <ChevronIcon />
        </Select.Icon>
      </Select.Trigger>
      <Select.Portal>
        <Select.Content class={choiceStyles.content}>
          <Select.Listbox class={choiceStyles.options} />
        </Select.Content>
      </Select.Portal>
    </Select>
  );
}
