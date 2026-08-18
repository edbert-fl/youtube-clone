"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { VideoSummary, getMe, getToken, listMyVideos } from "@/lib/api";
import { SiteNav } from "@/components/SiteNav";
import styles from "../page.module.css";

export default function MyVideosPage() {
  const [videos, setVideos] = useState<VideoSummary[]>([]);
  const [username, setUsername] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!getToken()) {
      setError("Sign in to see your videos.");
      return;
    }

    Promise.all([getMe(), listMyVideos()])
      .then(([profile, items]) => {
        setUsername(profile.username);
        setVideos(items);
      })
      .catch((err) => setError(err instanceof Error ? err.message : "Failed to load videos"));
  }, []);

  return (
    <main className={styles.main}>
      <SiteNav />
      <h1 className={styles.title}>My videos</h1>
      {username && <p className={styles.copy}>Signed in as {username}</p>}
      {error && <p className={styles.error}>{error}</p>}
      {!error && videos.length === 0 && <p className={styles.copy}>No videos yet. <Link href="/upload">Upload one</Link>.</p>}
      <ul className={styles.list}>
        {videos.map((video) => (
          <li key={video.id} className={styles.listItem}>
            <strong>{video.title}</strong>
            <span>{video.status}</span>
            <span>{new Date(video.createdAt).toLocaleString()}</span>
          </li>
        ))}
      </ul>
    </main>
  );
}
