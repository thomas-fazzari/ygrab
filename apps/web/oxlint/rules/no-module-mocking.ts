import { defineRule } from "@oxlint/plugins";

const MODULE_MOCKS = new Set(["mock.module", "vi.mock"]);

export const noModuleMocking = defineRule({
  meta: {
    type: "problem",
    docs: { description: "Bans module mocking with `mock.module` and `vi.mock` from `bun:test`." },
    messages: {
      moduleMock:
        "Module mocking replaces code behind the test's back. Pass the dependency in through a real interface, or use a faithful fake.",
    },
  },
  createOnce(context) {
    return {
      CallExpression(node) {
        const callee = node.callee;
        if (
          callee.type === "MemberExpression" &&
          !callee.computed &&
          callee.object.type === "Identifier" &&
          callee.property.type === "Identifier" &&
          MODULE_MOCKS.has(`${callee.object.name}.${callee.property.name}`)
        ) {
          context.report({ node, messageId: "moduleMock" });
        }
      },
    };
  },
});
