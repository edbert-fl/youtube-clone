import Link from "next/link";
import { VideoSummary } from "@/lib/api";
import styles from "../app/page.module.css";

type VideoGridProps = {
  videos: VideoSummary[];
  onDelete?: (video: VideoSummary) => void;
  deletingId?: string | null;
};

export function VideoGrid({ videos, onDelete, deletingId }: VideoGridProps) {
  if (videos.length === 0) {
    return null;
  }

  return (
    <ul className={styles.grid}>
      {videos.map((video) => (
        <li key={video.id} className={styles.cardItem}>
          <Link className={styles.card} href={`/watch/${video.id}`}>
            {video.thumbnailUrl ? (
              // Presigned MinIO URLs expire; skip next/image.
              // eslint-disable-next-line @next/next/no-img-element
              <img className={styles.thumb} src={video.thumbnailUrl} alt="" />
            ) : (
              <div className={styles.thumbPlaceholder}>{video.status}</div>
            )}
            <strong>{video.title}</strong>
            <span className={styles.meta}>{video.status}</span>
          </Link>
          {onDelete && (
            <button
              type="button"
              className={styles.deleteButton}
              disabled={deletingId === video.id}
              onClick={() => onDelete(video)}
            >
              {deletingId === video.id ? "Deleting…" : "Delete"}
            </button>
          )}
        </li>
      ))}
    </ul>
  );
}
