"use client";

import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { login, register } from "@/lib/api";
import styles from "../page.module.css";

export default function LoginPage() {
  const router = useRouter();
  const [mode, setMode] = useState<"signin" | "create">("signin");
  const [username, setUsername] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    setLoading(true);
    setError(null);

    try {
      if (mode === "create") {
        if (password !== confirmPassword) {
          throw new Error("Passwords do not match.");
        }
        await register(username.trim(), displayName.trim(), password);
      } else {
        await login(username.trim(), password);
      }
      router.push("/");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Something went wrong");
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className={styles.page}>
      <div className={styles.authTabs} role="tablist">
        <button
          type="button"
          role="tab"
          aria-selected={mode === "signin"}
          className={mode === "signin" ? styles.authTabActive : styles.authTab}
          onClick={() => {
            setMode("signin");
            setError(null);
          }}
        >
          Sign in
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={mode === "create"}
          className={mode === "create" ? styles.authTabActive : styles.authTab}
          onClick={() => {
            setMode("create");
            setError(null);
          }}
        >
          Create account
        </button>
      </div>
      <form onSubmit={onSubmit} className={styles.form}>
        <label>
          Username
          <input
            value={username}
            autoComplete="username"
            onChange={(e) => setUsername(e.target.value)}
            required
            minLength={3}
            maxLength={32}
          />
        </label>
        {mode === "create" && (
          <label>
            Display name
            <input
              value={displayName}
              autoComplete="name"
              onChange={(e) => setDisplayName(e.target.value)}
              required
              maxLength={128}
            />
          </label>
        )}
        <label>
          Password
          <input
            type="password"
            value={password}
            autoComplete={mode === "create" ? "new-password" : "current-password"}
            onChange={(e) => setPassword(e.target.value)}
            required
            minLength={8}
          />
        </label>
        {mode === "create" && (
          <label>
            Confirm password
            <input
              type="password"
              value={confirmPassword}
              autoComplete="new-password"
              onChange={(e) => setConfirmPassword(e.target.value)}
              required
              minLength={8}
            />
          </label>
        )}
        <button type="submit" disabled={loading}>
          {loading
            ? mode === "signin"
              ? "Signing in…"
              : "Creating account…"
            : mode === "signin"
              ? "Sign in"
              : "Create account"}
        </button>
      </form>
      {error && <p className={styles.error}>{error}</p>}
    </main>
  );
}
