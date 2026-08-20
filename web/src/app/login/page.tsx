"use client";

import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { devLogin } from "@/lib/api";
import { SiteNav } from "@/components/SiteNav";
import styles from "../page.module.css";

export default function LoginPage() {
  const router = useRouter();
  const [username, setUsername] = useState("demo");
  const [displayName, setDisplayName] = useState("Demo User");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    setLoading(true);
    setError(null);

    try {
      await devLogin(username.trim(), displayName.trim());
      router.push("/my-videos");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Login failed");
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className={styles.main}>
      <SiteNav />
      <h1 className={styles.title}>Dev login</h1>
      <p className={styles.copy}>Local JWT stub — Cognito Hosted UI comes later.</p>
      <form onSubmit={onSubmit} className={styles.form}>
        <label>
          Username
          <input value={username} onChange={(e) => setUsername(e.target.value)} required />
        </label>
        <label>
          Display name
          <input value={displayName} onChange={(e) => setDisplayName(e.target.value)} required />
        </label>
        <button type="submit" disabled={loading}>
          {loading ? "Signing in…" : "Sign in"}
        </button>
      </form>
      {error && <p className={styles.error}>{error}</p>}
    </main>
  );
}
