import Link from "next/link";
import { VideoSummary } from "@/lib/api";
import { DeleteButton } from "@/components/DeleteButton";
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
            <div className={styles.thumbWrap}>
              {video.thumbnailUrl ? (
                // Presigned MinIO URLs expire; skip next/image.
                // eslint-disable-next-line @next/next/no-img-element
                <img className={styles.thumb} src={video.thumbnailUrl} alt="" />
              ) : (
                <div className={styles.thumbPlaceholder}>{video.status}</div>
              )}
              <span className={styles.badge}>{video.status}</span>
            </div>
            <p className={styles.cardTitle}>{video.title}</p>
            <p className={styles.meta}>{new Date(video.createdAt).toLocaleDateString()}</p>
          </Link>
          {onDelete && (
            <DeleteButton
              label={`Delete “${video.title}”`}
              disabled={deletingId === video.id}
              onClick={() => onDelete(video)}
            />
          )}
        </li>
      ))}
    </ul>
  );
}
