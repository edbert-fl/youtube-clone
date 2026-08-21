"use client";

import { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { VideoDetail, VideoRendition, deleteVideo, getVideo } from "@/lib/api";
import { DeleteButton } from "@/components/DeleteButton";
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
      {error && <p className={styles.error}>{error}</p>}
      {video && (
        <>
          {source && video.status === "Ready" && (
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
          )}
          {video.thumbnailUrl && video.status !== "Ready" && (
            // Thumbnail URLs are short-lived MinIO presigns; skip next/image optimization.
            // eslint-disable-next-line @next/next/no-img-element
            <img src={video.thumbnailUrl} alt="" className={styles.thumb} />
          )}
          <h1 className={styles.watchTitle}>{video.title}</h1>
          {video.channelSlug && (
            <p className={styles.meta}>
              <Link className={styles.link} href={`/channel/${video.channelSlug}`}>
                {video.channelName ?? video.channelSlug}
              </Link>
            </p>
          )}
          <p className={styles.meta}>
            {video.status}
            {video.status === "Ready" && source ? ` · ${qualityLabel(source)}` : ""}
          </p>
          {video.status === "Failed" && video.failureReason && (
            <p className={styles.error}>{video.failureReason}</p>
          )}
          {video.status !== "Ready" && video.status !== "Failed" && (
            <p className={styles.copy}>Processing this video…</p>
          )}
          <div className={styles.actions}>
            {video.status === "Ready" &&
              (video.renditions ?? []).map((rendition) => (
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
            {video.isOwner && (
              <DeleteButton
                label={video ? `Delete “${video.title}”` : "Delete video"}
                disabled={deleting}
                onClick={() => void handleDelete()}
              />
            )}
          </div>
        </>
      )}
    </main>
  );
}
