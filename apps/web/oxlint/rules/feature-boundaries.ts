import { sep } from "node:path";

import { defineRule } from "@oxlint/plugins";
import type { ESTree } from "@oxlint/plugins";

const areaRanks = new Map([
  ["shared", 0],
  ["features", 1],
  ["app", 2],
]);

const layerRanks = new Map([
  ["model", 0],
  ["state", 1],
  ["ui", 2],
]);

interface Location {
  readonly area: string;
  readonly feature: string | undefined;
  readonly layer: string | undefined;
}

function locate(segments: readonly string[]): Location | undefined {
  const [area, feature, layer] = segments;
  if (area === undefined || !areaRanks.has(area)) {
    return undefined;
  }
  if (area !== "features") {
    return { area, feature: undefined, layer: undefined };
  }
  return { area, feature, layer };
}

function locateFile(filename: string): Location | undefined {
  const segments = filename.split(sep);
  const root = segments.lastIndexOf("src");
  return root === -1 ? undefined : locate(segments.slice(root + 1));
}

function locateImport(specifier: string): Location | undefined {
  return specifier.startsWith("@/") ? locate(specifier.slice(2).split("/")) : undefined;
}

function isAbove(ranks: ReadonlyMap<string, number>, target?: string, source?: string) {
  const targetRank = ranks.get(target ?? "");
  const sourceRank = ranks.get(source ?? "");
  return targetRank !== undefined && sourceRank !== undefined && targetRank > sourceRank;
}

function violation(source: Location, target: Location) {
  if (isAbove(areaRanks, target.area, source.area)) {
    return "upwardArea";
  }
  if (source.feature === undefined || target.feature === undefined) {
    return null;
  }
  if (source.feature !== target.feature) {
    return "crossFeature";
  }
  return isAbove(layerRanks, target.layer, source.layer) ? "upwardLayer" : null;
}

export const featureBoundaries = defineRule({
  meta: {
    type: "problem",
    docs: { description: "Keeps imports inside the app, feature and layer boundaries." },
    messages: {
      upwardArea:
        "`src/{{source}}` cannot import `src/{{target}}`. `app` imports `features`, which import `shared`.",
      crossFeature:
        "A feature cannot import another feature. Move the shared code to `src/shared`, or compose both features in `src/app`.",
      upwardLayer:
        "`{{source}}` cannot import `{{target}}` in a feature. `ui` imports `state`, which imports `model`.",
    },
  },
  createOnce(context) {
    function check(node: ESTree.Node, specifier: string) {
      const target = locateImport(specifier);
      const source = locateFile(context.filename);
      if (target === undefined || source === undefined) {
        return;
      }
      const messageId = violation(source, target);
      if (messageId === null) {
        return;
      }
      const upward = messageId === "upwardLayer";
      context.report({
        node,
        messageId,
        data: {
          source: (upward ? source.layer : source.area) ?? "",
          target: (upward ? target.layer : target.area) ?? "",
        },
      });
    }

    return {
      ImportDeclaration(node) {
        check(node.source, node.source.value);
      },
      ExportNamedDeclaration(node) {
        if (node.source !== null) {
          check(node.source, node.source.value);
        }
      },
      ExportAllDeclaration(node) {
        check(node.source, node.source.value);
      },
      ImportExpression(node) {
        if (node.source.type === "Literal") {
          check(node.source, String(node.source.value));
        }
      },
    };
  },
});
