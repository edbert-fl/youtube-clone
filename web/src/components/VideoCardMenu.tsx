"use client";

import { useEffect, useId, useRef, useState } from "react";
import { VideoSummary, VideoVisibility } from "@/lib/api";
import styles from "../app/page.module.css";

const VISIBILITIES: { value: VideoVisibility; label: string }[] = [
  { value: "Public", label: "Public" },
  { value: "Unlisted", label: "Unlisted" },
  { value: "Private", label: "Private" },
];

type VideoCardMenuProps = {
  video: VideoSummary;
  onVisibilityChange: (video: VideoSummary, visibility: VideoVisibility) => void;
  onDelete: (video: VideoSummary) => void;
  disabled?: boolean;
  updating?: boolean;
};

export function VideoCardMenu({
  video,
  onVisibilityChange,
  onDelete,
  disabled = false,
  updating = false,
}: VideoCardMenuProps) {
  const [open, setOpen] = useState(false);
  const menuId = useId();
  const rootRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) {
      return;
    }

    function onDocumentClick(event: MouseEvent) {
      if (rootRef.current && !rootRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    }

    function onEscape(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
      }
    }

    document.addEventListener("mousedown", onDocumentClick);
    document.addEventListener("keydown", onEscape);
    return () => {
      document.removeEventListener("mousedown", onDocumentClick);
      document.removeEventListener("keydown", onEscape);
    };
  }, [open]);

  const busy = disabled || updating;

  return (
    <div className={styles.cardMenu} ref={rootRef}>
      <button
        type="button"
        className={styles.cardMenuButton}
        aria-label={`Actions for ${video.title}`}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-controls={open ? menuId : undefined}
        disabled={busy}
        onClick={(event) => {
          event.preventDefault();
          event.stopPropagation();
          setOpen((current) => !current);
        }}
      >
        <MoreIcon />
      </button>
      {open && (
        <div className={styles.cardMenuPanel} id={menuId} role="menu">
          <p className={styles.cardMenuHeading}>Visibility</p>
          {VISIBILITIES.map(({ value, label }) => (
            <button
              key={value}
              type="button"
              role="menuitemradio"
              aria-checked={video.visibility === value}
              className={styles.cardMenuItem}
              disabled={busy || video.visibility === value}
              onClick={(event) => {
                event.stopPropagation();
                setOpen(false);
                onVisibilityChange(video, value);
              }}
            >
              <span>{label}</span>
              {video.visibility === value && <CheckIcon />}
            </button>
          ))}
          <hr className={styles.cardMenuDivider} />
          <button
            type="button"
            role="menuitem"
            className={`${styles.cardMenuItem} ${styles.cardMenuItemDanger}`}
            disabled={disabled}
            onClick={(event) => {
              event.stopPropagation();
              setOpen(false);
              onDelete(video);
            }}
          >
            Delete
          </button>
        </div>
      )}
    </div>
  );
}

function MoreIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M12 8c1.1 0 2-.9 2-2s-.9-2-2-2-2 .9-2 2 .9 2 2 2zm0 2c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2zm0 6c-1.1 0-2 .9-2 2s.9 2 2 2 2-.9 2-2-.9-2-2-2z" />
    </svg>
  );
}

function CheckIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z" />
    </svg>
  );
}
