import { expect, test } from "bun:test";

import { applyLogEvent, emptyLogFeed, MAX_LINES } from "@/features/diagnostics/model/logFeed.ts";
import { DISCONNECTED, LogEventNames } from "@/shared/api/events.ts";
import type { LogEntry } from "@/shared/api/schemas.ts";

const entry = (message: string): LogEntry => ({
  time: "2026-01-02T03:04:05Z",
  level: "information",
  source: "Test",
  message,
});

test("a snapshot after a disconnect replaces the lines and keeps the ids unique", () => {
  const before = applyLogEvent(emptyLogFeed, {
    event: LogEventNames.snapshot,
    data: [entry("a"), entry("b")],
  });
  const offline = applyLogEvent(before, { event: DISCONNECTED });
  const after = applyLogEvent(offline, { event: LogEventNames.snapshot, data: [entry("c")] });

  expect(after.lines.map((line) => [line.id, line.message])).toEqual([[2, "c"]]);
  expect(after.offline).toBe(false);
});

test("the feed keeps the newest lines", () => {
  const full = applyLogEvent(emptyLogFeed, {
    event: LogEventNames.snapshot,
    data: Array.from({ length: MAX_LINES }, (_, index) => entry(String(index))),
  });
  const next = applyLogEvent(full, { event: LogEventNames.entry, data: entry("new") });

  expect(next.lines).toHaveLength(MAX_LINES);
  expect(next.lines.at(0)?.message).toBe("1");
  expect(next.lines.at(-1)?.message).toBe("new");
});
