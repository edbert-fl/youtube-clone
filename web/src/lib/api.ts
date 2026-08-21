const API_BASE = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:8080";
const TOKEN_KEY = "ytc_access_token";

export type VideoVisibility = "Private" | "Unlisted" | "Public";
export type VideoStatus = "Draft" | "Uploading" | "Uploaded" | "Processing" | "Ready" | "Failed";

export type UserProfile = {
  id: string;
  username: string;
  displayName: string;
  channelId: string;
  channelSlug: string;
};

export type CreateVideoResponse = {
  videoId: string;
  uploadUrl: string;
  uploadHeaders: Record<string, string>;
  originalS3Key: string;
};

export type VideoSummary = {
  id: string;
  title: string;
  visibility: VideoVisibility;
  status: VideoStatus;
  createdAt: string;
  thumbnailUrl?: string | null;
  channelName?: string | null;
  channelSlug?: string | null;
};

export type VideoDetail = VideoSummary & {
  description?: string | null;
  originalS3Key?: string | null;
  durationSeconds?: number | null;
  width?: number | null;
  height?: number | null;
  failureReason?: string | null;
  renditions?: VideoRendition[];
  isOwner?: boolean;
};

export type ChannelDetail = {
  id: string;
  name: string;
  slug: string;
  description?: string | null;
  videos: VideoSummary[];
};

export type VideoRendition = {
  quality: string;
  url: string;
  width: number;
  height: number;
};

export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem(TOKEN_KEY);
}

export function setToken(token: string) {
  localStorage.setItem(TOKEN_KEY, token);
}

export function clearToken() {
  localStorage.removeItem(TOKEN_KEY);
}

export function logout() {
  clearToken();
}

async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getToken();
  const headers = new Headers(init.headers);

  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  if (init.body && !(init.body instanceof FormData) && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(`${API_BASE}${path}`, { ...init, headers });

  if (!response.ok) {
    const problem = await response.json().catch(() => ({ title: response.statusText }));
    throw new Error(problem.title ?? `Request failed (${response.status})`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export async function login(username: string, password: string) {
  await authenticate("/api/auth/login", { username, password });
}

export async function register(username: string, displayName: string, password: string) {
  await authenticate("/api/auth/register", { username, displayName, password });
}

async function authenticate(path: string, body: Record<string, string>) {
  const response = await fetch(`${API_BASE}${path}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

  if (!response.ok) {
    const problem = await response.json().catch(() => ({ title: response.statusText }));
    throw new Error(problem.title ?? "Authentication failed");
  }

  const data = (await response.json()) as { accessToken: string };
  setToken(data.accessToken);
}

export function getMe() {
  return apiFetch<UserProfile>("/api/me");
}

export function createVideo(payload: {
  title: string;
  description?: string;
  visibility: VideoVisibility;
  contentType: string;
  fileName: string;
}) {
  return apiFetch<CreateVideoResponse>("/api/videos", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function completeVideo(videoId: string, keepalive = false) {
  return apiFetch<VideoDetail>(`/api/videos/${videoId}/complete`, { method: "POST", keepalive });
}

export function deleteVideo(videoId: string, keepalive = false) {
  return apiFetch<void>(`/api/videos/${videoId}`, { method: "DELETE", keepalive });
}

export function updateVideo(
  videoId: string,
  payload: {
    title: string;
    description?: string | null;
    visibility: VideoVisibility;
  },
) {
  return apiFetch<VideoDetail>(`/api/videos/${videoId}`, {
    method: "PATCH",
    body: JSON.stringify(payload),
  });
}

export async function setVideoVisibility(videoId: string, visibility: VideoVisibility) {
  const detail = await getVideo(videoId);
  return updateVideo(videoId, {
    title: detail.title,
    description: detail.description,
    visibility,
  });
}

export function listMyVideos() {
  return apiFetch<VideoSummary[]>("/api/videos");
}

export function listFeed(search?: string) {
  const query = search?.trim() ? `?q=${encodeURIComponent(search.trim())}` : "";
  return apiFetch<VideoSummary[]>(`/api/feed${query}`);
}

export function getVideo(videoId: string) {
  return apiFetch<VideoDetail>(`/api/videos/${videoId}`);
}

export function getChannel(slug: string) {
  return apiFetch<ChannelDetail>(`/api/channels/${encodeURIComponent(slug)}`);
}

export { API_BASE };
