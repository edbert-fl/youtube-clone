"use client";

import { FormEvent, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { completeVideo, createVideo, deleteVideo, getToken } from "@/lib/api";
import styles from "../page.module.css";

export default function UploadPage() {
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [visibility, setVisibility] = useState<"Private" | "Unlisted" | "Public">("Public");
  const [file, setFile] = useState<File | null>(null);
  const [progress, setProgress] = useState(0);
  const [status, setStatus] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [watchId, setWatchId] = useState<string | null>(null);
  const sessionRef = useRef({ videoId: null as string | null, putDone: false, completed: false });
  const xhrRef = useRef<XMLHttpRequest | null>(null);

  useEffect(() => {
    const abandonOrFinish = () => {
      const { videoId, putDone, completed } = sessionRef.current;
      xhrRef.current?.abort();
      if (!videoId || completed) {
        return;
      }

      if (putDone) {
        void completeVideo(videoId, true);
        return;
      }

      void deleteVideo(videoId, true);
    };

    window.addEventListener("pagehide", abandonOrFinish);
    return () => window.removeEventListener("pagehide", abandonOrFinish);
  }, []);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    if (!file) {
      setError("Choose a video file first.");
      return;
    }

    if (!getToken()) {
      setError("Sign in first.");
      return;
    }

    setError(null);
    setWatchId(null);
    setStatus("Creating upload session…");
    setProgress(0);
    sessionRef.current = { videoId: null, putDone: false, completed: false };

    try {
      const session = await createVideo({
        title,
        description: description || undefined,
        visibility,
        contentType: file.type || "video/mp4",
        fileName: file.name,
      });
      sessionRef.current.videoId = session.videoId;

      setStatus("Uploading to object storage…");

      await new Promise<void>((resolve, reject) => {
        const xhr = new XMLHttpRequest();
        xhrRef.current = xhr;
        xhr.open("PUT", session.uploadUrl);
        Object.entries(session.uploadHeaders).forEach(([key, value]) => {
          xhr.setRequestHeader(key, value);
        });

        xhr.upload.onprogress = (progressEvent) => {
          if (progressEvent.lengthComputable) {
            setProgress(Math.round((progressEvent.loaded / progressEvent.total) * 100));
          }
        };

        xhr.onload = () => {
          if (xhr.status >= 200 && xhr.status < 300) {
            resolve();
          } else {
            reject(new Error(`Upload failed (${xhr.status})`));
          }
        };

        xhr.onerror = () => reject(new Error("Upload failed"));
        xhr.onabort = () => reject(new Error("Upload cancelled"));
        xhr.send(file);
      });

      sessionRef.current.putDone = true;
      xhrRef.current = null;
      setStatus("Completing upload…");
      await completeVideo(session.videoId);
      sessionRef.current.completed = true;
      setStatus(`Queued for processing — open the watch page to wait until it is ready.`);
      setProgress(100);
      setWatchId(session.videoId);
    } catch (err) {
      xhrRef.current = null;
      const { videoId, putDone, completed } = sessionRef.current;
      if (videoId && !putDone && !completed) {
        void deleteVideo(videoId);
        sessionRef.current.videoId = null;
      }
      setError(err instanceof Error ? err.message : "Upload failed");
      setStatus(null);
    }
  }

  return (
    <main className={styles.page}>
      <h1 className={styles.title}>Upload</h1>
      <form onSubmit={onSubmit} className={styles.form}>
        <label>
          Title
          <input value={title} onChange={(e) => setTitle(e.target.value)} required />
        </label>
        <label>
          Description
          <textarea value={description} onChange={(e) => setDescription(e.target.value)} rows={3} />
        </label>
        <label>
          Visibility
          <select
            value={visibility}
            onChange={(e) => setVisibility(e.target.value as "Private" | "Unlisted" | "Public")}
          >
            <option value="Public">Public</option>
            <option value="Unlisted">Unlisted</option>
            <option value="Private">Private</option>
          </select>
        </label>
        <label>
          Video file
          <input
            type="file"
            accept="video/mp4,video/webm,video/quicktime"
            onChange={(e) => setFile(e.target.files?.[0] ?? null)}
            required
          />
        </label>
        <button type="submit">Upload</button>
      </form>
      {progress > 0 && <p className={styles.meta}>Upload progress: {progress}%</p>}
      {status && <p className={styles.meta}>{status}</p>}
      {watchId && (
        <p className={styles.copy}>
          <Link className={styles.link} href={`/watch/${watchId}`}>Watch this video</Link>
          {" · "}
          <Link className={styles.link} href="/my-videos">My videos</Link>
        </p>
      )}
      {error && <p className={styles.error}>{error}</p>}
    </main>
  );
}
