"use client";

import { useEffect, useState } from "react";
import { useParams } from "next/navigation";
import { ChannelDetail, getChannel } from "@/lib/api";
import { VideoGrid } from "@/components/VideoGrid";
import styles from "../../page.module.css";

export default function ChannelPage() {
  const params = useParams<{ slug: string }>();
  const [channel, setChannel] = useState<ChannelDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    void getChannel(params.slug)
      .then(setChannel)
      .catch((err) => setError(err instanceof Error ? err.message : "Channel not found"));
  }, [params.slug]);

  return (
    <main className={styles.page}>
      {error && <p className={styles.error}>{error}</p>}
      {channel && (
        <>
          <h1 className={styles.title}>{channel.name}</h1>
          <p className={styles.meta}>@{channel.slug}</p>
          {channel.description && <p className={styles.copy}>{channel.description}</p>}
          {channel.videos.length === 0 ? (
            <p className={styles.copy}>No public videos on this channel yet.</p>
          ) : (
            <VideoGrid videos={channel.videos} />
          )}
        </>
      )}
    </main>
  );
}
