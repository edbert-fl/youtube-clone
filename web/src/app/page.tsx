import Link from "next/link";
import styles from "./page.module.css";
import { SiteNav } from "@/components/SiteNav";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:8080";

export default function Home() {
  return (
    <main className={styles.main}>
      <SiteNav />
      <p className={styles.brand}>YouTube Clone</p>
      <h1 className={styles.title}>Phase 1 — upload & metadata</h1>
      <p className={styles.copy}>
        Sign in, upload a video to object storage, and track it in Postgres. Processing comes in Phase 2.
      </p>
      <p className={styles.meta}>
        API base: <code>{apiBaseUrl}</code>
      </p>
      <div className={styles.actions}>
        <Link className={styles.link} href="/login">Dev login</Link>
        <Link className={styles.link} href="/upload">Upload a video</Link>
        <Link className={styles.link} href="/my-videos">My videos</Link>
        <a className={styles.link} href={`${apiBaseUrl}/swagger`}>
          API Swagger
        </a>
      </div>
    </main>
  );
}
