import { action, createOptimistic, createSignal, useContext } from "solid-js";
import { match } from "ts-pattern";

import { HTTP_UNAUTHORIZED, login } from "@/shared/api/client.ts";
import type { ApiResult } from "@/shared/api/client.ts";
import { failureOf } from "@/shared/api/failures.ts";
import { RouterContext } from "@/shared/router.tsx";
import { nextAfterLogin } from "@/shared/session.ts";

const HTTP_TOO_MANY_REQUESTS = 429;

const loginFailureOf = (result: ApiResult<null>) =>
  match(result)
    .with({ kind: "problem", status: HTTP_UNAUTHORIZED }, () => "Wrong token.")
    .with(
      { kind: "problem", status: HTTP_TOO_MANY_REQUESTS },
      () => "Too many attempts. Try again in a minute.",
    )
    .otherwise(failureOf);

export function createSignIn() {
  const router = useContext(RouterContext);
  const [failure, setFailure] = createSignal<string | null>(null);
  const [sending, setSending] = createOptimistic(false);

  const signIn = action(async function* (token: string) {
    setSending(true);
    const result = await login({ token });
    yield;
    setFailure(loginFailureOf(result));
    if (result.kind === "ok") {
      router.navigate(nextAfterLogin(router.query()), { replace: true });
    }
  });

  return { failure, sending, signIn };
}
