"use client";

import { Suspense, useEffect, useState } from "react";
import { useSearchParams } from "next/navigation";
import Link from "next/link";
import { VideoSummary, listFeed } from "@/lib/api";
import { VideoGrid } from "@/components/VideoGrid";
import styles from "./page.module.css";

function HomeContent() {
  const searchParams = useSearchParams();
  const query = searchParams.get("q") ?? "";
  const [videos, setVideos] = useState<VideoSummary[] | null>(null);

  useEffect(() => {
    void listFeed(query || undefined)
      .then(setVideos)
      .catch(() => setVideos([]));
  }, [query]);

  return (
    <main className={styles.page}>
      {query && (
        <p className={styles.copy}>
          Results for <strong>{query}</strong>
        </p>
      )}
      {videos && videos.length === 0 && (
        <p className={styles.copy}>
          {query ? "No videos match your search." : "No public videos yet."}
          {" "}
          <Link className={styles.link} href="/upload">Upload one</Link>.
        </p>
      )}
      {videos && videos.length > 0 && <VideoGrid videos={videos} showChannel />}
    </main>
  );
}

export default function Home() {
  return (
    <Suspense fallback={<main className={styles.page} />}>
      <HomeContent />
    </Suspense>
  );
}
