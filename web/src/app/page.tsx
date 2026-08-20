"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { VideoSummary, getToken, listMyVideos } from "@/lib/api";
import { SiteNav } from "@/components/SiteNav";
import { VideoGrid } from "@/components/VideoGrid";
import styles from "./page.module.css";

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:8080";

export default function Home() {
  const [videos, setVideos] = useState<VideoSummary[] | null>(null);
  const [signedIn, setSignedIn] = useState(false);

  useEffect(() => {
    if (!getToken()) {
      setSignedIn(false);
      setVideos([]);
      return;
    }

    setSignedIn(true);
    void listMyVideos()
      .then(setVideos)
      .catch(() => setVideos([]));
  }, []);

  return (
    <main className={styles.library}>
      <SiteNav />
      <p className={styles.brand}>YouTube Clone</p>
      <h1 className={styles.title}>Your videos</h1>
      <p className={styles.copy}>
        Files in MinIO only show here after upload is completed and transcode finishes.
        Open <Link className={styles.link} href="/my-videos">My videos</Link> or sign in if the grid is empty.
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
      {signedIn && videos && videos.length > 0 && <VideoGrid videos={videos} />}
      {signedIn && videos && videos.length === 0 && (
        <p className={styles.copy}>No completed videos for this account yet.</p>
      )}
    </main>
  );
}
