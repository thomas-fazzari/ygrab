import { createSignal, Show } from "solid-js";
import ArrowIcon from "~icons/solar/arrow-right-linear";
import LockIcon from "~icons/solar/lock-keyhole-minimalistic-linear";

import { createSignIn } from "@/features/login/state/signIn.ts";
import { Field } from "@/shared/ui/Field.tsx";
import { IconButton } from "@/shared/ui/IconControl.tsx";
import { Logo } from "@/shared/ui/Logo.tsx";
import styles from "./LoginPage.module.css";

function LoginForm() {
  const [token, setToken] = createSignal("");
  const { failure, sending, signIn } = createSignIn();

  const submit = (event: SubmitEvent) => {
    event.preventDefault();
    if (!sending()) {
      void signIn(token());
    }
  };

  return (
    <form onSubmit={submit}>
      <Field>
        <LockIcon />
        <input
          type="password"
          autocomplete="current-password"
          aria-label="Token"
          aria-describedby="login-help"
          placeholder="token"
          required
          autofocus
          value={token()}
          onInput={(event) => {
            setToken(event.currentTarget.value);
          }}
        />
        <IconButton type="submit" label="Sign in" main disabled={sending()}>
          <ArrowIcon />
        </IconButton>
      </Field>
      <Show when={failure()}>
        {(message) => (
          <p class={styles.failure} role="alert">
            {message()}
          </p>
        )}
      </Show>
    </form>
  );
}

export function LoginPage() {
  return (
    <div class={styles.page}>
      <Logo />
      <LoginForm />
      <p id="login-help" class={styles.help}>
        Set the token with <code>YGRAB_TOKEN</code>, or as <code>Token</code> under{" "}
        <code>Auth</code> in <code>ygrab.yaml</code>. Without either, the token is in the{" "}
        <code>auth-token</code> file of the data folder.
      </p>
    </div>
  );
}
