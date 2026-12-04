import { expect, test } from "bun:test";

import { highlight } from "@/features/diagnostics/model/logText.ts";

test("highlight marks every match without changing the case of the text", () => {
  expect(highlight("Job job JOB", "job")).toEqual([
    { text: "Job", match: true },
    { text: " ", match: false },
    { text: "job", match: true },
    { text: " ", match: false },
    { text: "JOB", match: true },
  ]);
});
