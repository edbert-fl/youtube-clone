"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { VideoSummary, getToken, listMyVideos } from "@/lib/api";
import { VideoGrid } from "@/components/VideoGrid";
import styles from "./page.module.css";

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
    <main className={styles.page}>
      {!signedIn && (
        <p className={styles.copy}>
          <Link className={styles.link} href="/login">Sign in</Link> to see your videos.
        </p>
      )}
      {signedIn && videos && videos.length === 0 && (
        <p className={styles.copy}>
          No videos yet. <Link className={styles.link} href="/upload">Upload one</Link>.
        </p>
      )}
      {signedIn && videos && videos.length > 0 && <VideoGrid videos={videos} />}
    </main>
  );
}
