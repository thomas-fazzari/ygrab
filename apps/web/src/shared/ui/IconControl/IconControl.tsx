import { Tooltip } from "@kobalte/core/tooltip";
import type { JSX } from "@solidjs/web";

import { Link } from "@/shared/router.tsx";
import styles from "./IconControl.module.css";

interface IconControlProps {
  /** Names the control, for screen readers and in its tooltip. */
  readonly label: string;
  /** Completes the name for screen readers, such as the item that a row action acts on. */
  readonly subject?: string;
  /** Shows the icon in the text color, for the main action of a row. */
  readonly main?: boolean;
  readonly children: JSX.Element;
}

interface IconButtonProps extends IconControlProps {
  readonly tooltipAbove?: boolean;
  readonly type?: "button" | "submit";
  readonly onClick?: () => void;
  readonly disabled?: boolean;
}

interface IconLinkProps extends IconControlProps {
  readonly href: string;
  readonly current?: boolean;
  /** Saves the target as a file instead of opening it. */
  readonly download?: boolean;
  /** Opens the target in a new tab, without telling it which page linked to it. */
  readonly newTab?: boolean;
}

/** Renders a button that shows only its icon, with its label in a tooltip. */
export function IconButton(props: IconButtonProps) {
  return (
    <WithTooltip label={props.label} above={props.tooltipAbove}>
      <Tooltip.Trigger
        class={styles.control}
        data-main={props.main}
        type={props.type ?? "button"}
        disabled={props.disabled}
        onClick={() => {
          props.onClick?.();
        }}
      >
        <Content {...props} />
      </Tooltip.Trigger>
    </WithTooltip>
  );
}

/** Renders a link that shows only its icon, with its label in a tooltip. */
export function IconLink(props: IconLinkProps) {
  return (
    <WithTooltip label={props.label}>
      <Tooltip.Trigger
        as={Link}
        class={styles.control}
        data-main={props.main}
        href={props.href}
        download={props.download === true ? "" : undefined}
        target={props.newTab === true ? "_blank" : undefined}
        rel={props.newTab === true ? "noopener noreferrer" : undefined}
        aria-current={props.current === true ? "page" : undefined}
      >
        <Content {...props} />
      </Tooltip.Trigger>
    </WithTooltip>
  );
}

function Content(props: IconControlProps) {
  return (
    <>
      {props.children}
      <span class="visually-hidden">
        {props.subject === undefined ? props.label : `${props.label} ${props.subject}`}
      </span>
    </>
  );
}

interface WithTooltipProps {
  readonly label: string;
  readonly above?: boolean | undefined;
  readonly children: JSX.Element;
}

function WithTooltip(props: WithTooltipProps) {
  return (
    <Tooltip placement={props.above === true ? "top" : "bottom"} gutter={4}>
      {props.children}
      <Tooltip.Portal>
        <Tooltip.Content class={styles.panel}>{props.label}</Tooltip.Content>
      </Tooltip.Portal>
    </Tooltip>
  );
}
