"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { VideoSummary, VideoVisibility, deleteVideo, getMe, getToken, listMyVideos, setVideoVisibility } from "@/lib/api";
import { VideoGrid } from "@/components/VideoGrid";
import styles from "../page.module.css";

const PENDING = new Set(["Uploaded", "Processing"]);

export default function MyVideosPage() {
  const [videos, setVideos] = useState<VideoSummary[]>([]);
  const [username, setUsername] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [deletingId, setDeletingId] = useState<string | null>(null);
  const [updatingId, setUpdatingId] = useState<string | null>(null);

  useEffect(() => {
    if (!getToken()) {
      setError("Sign in to see your videos.");
      return;
    }

    let cancelled = false;
    let timer: number | undefined;

    async function load() {
      try {
        const [profile, items] = await Promise.all([getMe(), listMyVideos()]);
        if (cancelled) return;
        setUsername(profile.username);
        setVideos(items);
        setError(null);
        if (!items.some((video) => PENDING.has(video.status)) && timer !== undefined) {
          window.clearInterval(timer);
          timer = undefined;
        }
      } catch (err) {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Failed to load videos");
        }
      }
    }

    void load();
    timer = window.setInterval(() => {
      void load();
    }, 3000);

    return () => {
      cancelled = true;
      window.clearInterval(timer);
    };
  }, []);

  const pending = videos.some((video) => PENDING.has(video.status));

  async function handleDelete(video: VideoSummary) {
    if (!window.confirm(`Delete “${video.title}”? This hides it from your library.`)) {
      return;
    }

    setDeletingId(video.id);
    try {
      await deleteVideo(video.id);
      setVideos((current) => current.filter((item) => item.id !== video.id));
      setError(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to delete video");
    } finally {
      setDeletingId(null);
    }
  }

  async function handleVisibilityChange(video: VideoSummary, visibility: VideoVisibility) {
    if (video.visibility === visibility) {
      return;
    }

    setUpdatingId(video.id);
    try {
      await setVideoVisibility(video.id, visibility);
      setVideos((current) =>
        current.map((item) => (item.id === video.id ? { ...item, visibility } : item)),
      );
      setError(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to update visibility");
    } finally {
      setUpdatingId(null);
    }
  }

  return (
    <main className={styles.page}>
      <h1 className={styles.title}>Library</h1>
      {username && <p className={styles.copy}>Signed in as {username}</p>}
      {pending && <p className={styles.meta}>Processing… this list refreshes every few seconds.</p>}
      {error && <p className={styles.error}>{error}</p>}
      {!error && videos.length === 0 && <p className={styles.copy}>No videos yet. <Link href="/upload">Upload one</Link>.</p>}
      <VideoGrid
        videos={videos}
        onDelete={handleDelete}
        onVisibilityChange={handleVisibilityChange}
        deletingId={deletingId}
        updatingId={updatingId}
      />
    </main>
  );
}
