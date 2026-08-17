import styles from "./page.module.css";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:8080";

export default function Home() {
  return (
    <main className={styles.main}>
      <p className={styles.brand}>YouTube Clone</p>
      <h1 className={styles.title}>Phase 0 is up</h1>
      <p className={styles.copy}>
        Local foundations: API health, Postgres migrations, and this placeholder UI.
      </p>
      <p className={styles.meta}>
        API base: <code>{apiBaseUrl}</code>
      </p>
      <a className={styles.link} href={`${apiBaseUrl}/health`}>
        Check API health
      </a>
    </main>
  );
}
