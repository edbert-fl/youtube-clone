"use client";

import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { FormEvent, useEffect, useRef, useState } from "react";
import { clearToken, getMe, getToken, logout, type UserProfile } from "@/lib/api";
import styles from "./shell.module.css";

const baseLinks = [
  { href: "/", label: "Home", icon: HomeIcon },
  { href: "/my-videos", label: "Library", icon: LibraryIcon },
  { href: "/upload", label: "Create", icon: CreateIcon },
];

export function AppShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const searchParams = useSearchParams();
  const [open, setOpen] = useState(true);
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [menuOpen, setMenuOpen] = useState(false);
  const [searchQuery, setSearchQuery] = useState("");
  const menuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    setSearchQuery(searchParams.get("q") ?? "");
  }, [searchParams]);

  useEffect(() => {
    if (!getToken()) {
      setProfile(null);
      return;
    }

    void getMe()
      .then(setProfile)
      .catch(() => {
        clearToken();
        setProfile(null);
      });
  }, [pathname]);

  useEffect(() => {
    setMenuOpen(false);
  }, [pathname]);

  useEffect(() => {
    function onPointerDown(event: MouseEvent) {
      if (!menuRef.current?.contains(event.target as Node)) {
        setMenuOpen(false);
      }
    }

    document.addEventListener("pointerdown", onPointerDown);
    return () => document.removeEventListener("pointerdown", onPointerDown);
  }, []);

  function handleLogout() {
    logout();
    setProfile(null);
    setMenuOpen(false);
    router.push("/");
  }

  function handleSearch(event: FormEvent) {
    event.preventDefault();
    const trimmed = searchQuery.trim();
    router.push(trimmed ? `/?q=${encodeURIComponent(trimmed)}` : "/");
  }

  const initial = profile
    ? (profile.displayName.trim()[0] || profile.username[0] || "?").toUpperCase()
    : null;

  return (
    <div className={styles.shell}>
      <header className={styles.header}>
        <button
          type="button"
          className={styles.iconButton}
          aria-label={open ? "Hide menu" : "Show menu"}
          onClick={() => setOpen((value) => !value)}
        >
          <MenuIcon />
        </button>
        <Link href="/" className={styles.brand}>
          <span className={styles.play} aria-hidden>
            <PlayIcon />
          </span>
          YouTube<span>Clone</span>
        </Link>
        <form className={styles.search} onSubmit={handleSearch}>
          <input
            type="search"
            placeholder="Search"
            value={searchQuery}
            onChange={(event) => setSearchQuery(event.target.value)}
            aria-label="Search videos"
          />
        </form>
        <Link href="/upload" className={styles.create}>
          + Create
        </Link>
        {profile ? (
          <div className={styles.userMenu} ref={menuRef}>
            <button
              type="button"
              className={styles.avatar}
              aria-label={`Account menu for ${profile.displayName}`}
              aria-expanded={menuOpen}
              onClick={() => setMenuOpen((value) => !value)}
            >
              {initial}
            </button>
            {menuOpen && (
              <div className={styles.menu}>
                <p className={styles.menuName}>{profile.displayName}</p>
                <p className={styles.menuHandle}>@{profile.username}</p>
                <button type="button" className={styles.menuAction} onClick={handleLogout}>
                  Sign out
                </button>
              </div>
            )}
          </div>
        ) : (
          <Link href="/login" className={styles.avatar} aria-label="Sign in">
            <UserIcon />
          </Link>
        )}
      </header>
      <div className={styles.body}>
        <aside className={`${styles.sidebar} ${open ? "" : styles.sidebarClosed}`}>
          {baseLinks.map((link) => {
            const active = pathname === link.href;
            const Icon = link.icon;
            return (
              <Link
                key={link.href}
                href={link.href}
                className={`${styles.navItem} ${active ? styles.navItemActive : ""}`}
              >
                <Icon />
                {open && <span>{link.label}</span>}
              </Link>
            );
          })}
          {profile ? (
            <button
              type="button"
              className={styles.navItem}
              onClick={handleLogout}
            >
              <SignOutIcon />
              {open && <span>Sign out</span>}
            </button>
          ) : (
            <Link
              href="/login"
              className={`${styles.navItem} ${pathname === "/login" ? styles.navItemActive : ""}`}
            >
              <UserIcon />
              {open && <span>Sign in</span>}
            </Link>
          )}
        </aside>
        <div className={styles.content}>{children}</div>
      </div>
    </div>
  );
}

function MenuIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M3 18h18v-2H3v2zm0-5h18v-2H3v2zm0-7v2h18V6H3z" />
    </svg>
  );
}

function PlayIcon() {
  return (
    <svg width="20" height="14" viewBox="0 0 20 14" aria-hidden>
      <rect width="20" height="14" rx="4" fill="#ff0000" />
      <path d="M8 3.5v7l6-3.5-6-3.5z" fill="#fff" />
    </svg>
  );
}

function HomeIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M10 20v-6h4v6h5v-8h3L12 3 2 12h3v8z" />
    </svg>
  );
}

function LibraryIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M4 6H2v14c0 1.1.9 2 2 2h14v-2H4V6zm16-4H8c-1.1 0-2 .9-2 2v12c0 1.1.9 2 2 2h12c1.1 0 2-.9 2-2V4c0-1.1-.9-2-2-2zm-8 12.5v-9l6 4.5-6 4.5z" />
    </svg>
  );
}

function CreateIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M17 10.5V7c0-.55-.45-1-1-1H4c-.55 0-1 .45-1 1v10c0 .55.45 1 1 1h12c.55 0 1-.45 1-1v-3.5l4 4v-11l-4 4z" />
    </svg>
  );
}

function UserIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z" />
    </svg>
  );
}

function SignOutIcon() {
  return (
    <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M17 7l-1.41 1.41L18.17 11H8v2h10.17l-2.58 2.58L17 17l5-5-5-5zM4 5h8V3H4c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h8v-2H4V5z" />
    </svg>
  );
}
