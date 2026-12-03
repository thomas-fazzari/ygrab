import { defineRule } from "@oxlint/plugins";
import type { ESTree, SourceCode } from "@oxlint/plugins";

type ReflectMethod = "apply" | "get";

function isGlobalReflectCall(
  sourceCode: SourceCode,
  node: ESTree.CallExpression,
  method: ReflectMethod,
) {
  const callee = node.callee;
  if (callee.type !== "MemberExpression") {
    return false;
  }
  const { object, property } = callee;
  if (object.type !== "Identifier" || object.name !== "Reflect") {
    return false;
  }
  const named = callee.computed
    ? property.type === "Literal" && property.value === method
    : property.type === "Identifier" && property.name === method;
  return named && sourceCode.isGlobalReference(object);
}

function reflectBan(method: ReflectMethod, message: string) {
  return defineRule({
    meta: {
      type: "problem",
      docs: { description: `Bans \`Reflect.${method}\`.` },
      messages: { reflectCall: message },
    },
    createOnce(context) {
      return {
        CallExpression(node) {
          if (isGlobalReflectCall(context.sourceCode, node, method)) {
            context.report({ node, messageId: "reflectCall" });
          }
        },
      };
    },
  });
}

export const noReflectGet = reflectBan(
  "get",
  "`Reflect.get` reads a property that no type describes. Parse the value into a named type, then read the property.",
);

export const noReflectApply = reflectBan(
  "apply",
  "`Reflect.apply` calls a function that no type describes. Call the typed function, or put the dispatch behind a named interface.",
);
