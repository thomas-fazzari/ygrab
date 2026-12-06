import { createSignal } from "solid-js";
import ArrowIcon from "~icons/solar/arrow-right-linear";
import LockIcon from "~icons/solar/lock-keyhole-minimalistic-linear";

import { createSignIn } from "@/features/login/state/signIn.ts";
import { Field } from "@/shared/ui/Field/Field.tsx";
import { IconButton } from "@/shared/ui/IconControl/IconControl.tsx";
import { Logo } from "@/shared/ui/Logo/Logo.tsx";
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
      <Field
        label="Token"
        icon={<LockIcon />}
        type="password"
        autocomplete="current-password"
        describedBy="login-help"
        placeholder="token"
        required
        autofocus
        value={token()}
        onChange={(value) => {
          setToken(value);
        }}
        error={failure() ?? undefined}
      >
        <IconButton type="submit" label="Sign in" main disabled={sending()}>
          <ArrowIcon />
        </IconButton>
      </Field>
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
