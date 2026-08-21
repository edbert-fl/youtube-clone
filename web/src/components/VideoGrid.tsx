import Link from "next/link";
import { VideoSummary, VideoVisibility } from "@/lib/api";
import { VideoCardMenu } from "@/components/VideoCardMenu";
import styles from "../app/page.module.css";

type VideoGridProps = {
  videos: VideoSummary[];
  onDelete?: (video: VideoSummary) => void;
  onVisibilityChange?: (video: VideoSummary, visibility: VideoVisibility) => void;
  deletingId?: string | null;
  updatingId?: string | null;
  showChannel?: boolean;
};

export function VideoGrid({
  videos,
  onDelete,
  onVisibilityChange,
  deletingId,
  updatingId,
  showChannel,
}: VideoGridProps) {
  if (videos.length === 0) {
    return null;
  }

  const showOwnerMenu = Boolean(onDelete && onVisibilityChange);

  return (
    <ul className={styles.grid}>
      {videos.map((video) => (
        <li key={video.id} className={styles.cardItem}>
          <Link className={styles.cardThumbLink} href={`/watch/${video.id}`}>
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
          </Link>
          <div className={styles.cardBody}>
            <Link className={styles.cardTitleLink} href={`/watch/${video.id}`}>
              <p className={styles.cardTitle}>{video.title}</p>
            </Link>
            {showOwnerMenu && (
              <VideoCardMenu
                video={video}
                onDelete={onDelete!}
                onVisibilityChange={onVisibilityChange!}
                disabled={deletingId === video.id}
                updating={updatingId === video.id}
              />
            )}
          </div>
          {showChannel && video.channelSlug ? (
            <p className={styles.meta}>
              <Link className={styles.link} href={`/channel/${video.channelSlug}`}>
                {video.channelName ?? video.channelSlug}
              </Link>
            </p>
          ) : (
            <p className={styles.meta}>{new Date(video.createdAt).toLocaleDateString()}</p>
          )}
        </li>
      ))}
    </ul>
  );
}
