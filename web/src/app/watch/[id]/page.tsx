"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { VideoDetail, VideoRendition, deleteVideo, getToken, getVideo } from "@/lib/api";
import { SiteNav } from "@/components/SiteNav";
import styles from "../../page.module.css";

function qualityLabel(rendition: VideoRendition) {
  const name = rendition.quality === "Lq" ? "Low" : "High";
  return `${name} (${rendition.height}p)`;
}

export default function WatchPage() {
  const params = useParams<{ id: string }>();
  const router = useRouter();
  const [video, setVideo] = useState<VideoDetail | null>(null);
  const [quality, setQuality] = useState<"Hq" | "Lq">("Hq");
  const [error, setError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    if (!getToken()) {
      setError("Sign in to watch.");
      return;
    }

    let cancelled = false;
    let timer: number | undefined;

    async function load() {
      try {
        const detail = await getVideo(params.id);
        if (!cancelled) {
          setVideo(detail);
          setError(null);
          if ((detail.status === "Ready" || detail.status === "Failed") && timer !== undefined) {
            window.clearInterval(timer);
            timer = undefined;
          }
        }
      } catch (err) {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Failed to load video");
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
  }, [params.id]);

  const source = useMemo(() => {
    const renditions = video?.renditions ?? [];
    return renditions.find((item) => item.quality === quality) ?? renditions[0];
  }, [video, quality]);

  async function handleDelete() {
    if (!video) {
      return;
    }
    if (!window.confirm(`Delete “${video.title}”? This hides it from your library.`)) {
      return;
    }

    setDeleting(true);
    try {
      await deleteVideo(video.id);
      router.push("/my-videos");
    } catch (err) {
      setDeleting(false);
      setError(err instanceof Error ? err.message : "Failed to delete video");
    }
  }

  return (
    <main className={styles.watch}>
      <SiteNav />
      {error && <p className={styles.error}>{error}</p>}
      {video && (
        <>
          <h1 className={styles.title}>{video.title}</h1>
          <p className={styles.meta}>Status: {video.status}</p>
          <div className={styles.actions}>
            <button
              type="button"
              className={styles.deleteButton}
              disabled={deleting}
              onClick={() => void handleDelete()}
            >
              {deleting ? "Deleting…" : "Delete video"}
            </button>
          </div>
          {video.status === "Failed" && video.failureReason && (
            <p className={styles.error}>{video.failureReason}</p>
          )}
          {video.status !== "Ready" && video.status !== "Failed" && (
            <p className={styles.copy}>Waiting for transcode…</p>
          )}
          {video.thumbnailUrl && video.status !== "Ready" && (
            // Thumbnail URLs are short-lived MinIO presigns; skip next/image optimization.
            // eslint-disable-next-line @next/next/no-img-element
            <img src={video.thumbnailUrl} alt="" style={{ maxWidth: "100%" }} />
          )}
          {source && video.status === "Ready" && (
            <>
              <div className={styles.player}>
                <video
                  key={source.url}
                  controls
                  playsInline
                  preload="metadata"
                  src={source.url}
                  poster={video.thumbnailUrl ?? undefined}
                />
              </div>
              <p className={styles.meta}>Playing {qualityLabel(source)}</p>
              <div className={styles.actions}>
                {(video.renditions ?? []).map((rendition) => (
                  <button
                    key={rendition.quality}
                    type="button"
                    className={styles.qualityButton}
                    aria-pressed={rendition.quality === quality}
                    onClick={() => setQuality(rendition.quality as "Hq" | "Lq")}
                  >
                    {qualityLabel(rendition)}
                  </button>
                ))}
              </div>
            </>
          )}
        </>
      )}
    </main>
  );
}
