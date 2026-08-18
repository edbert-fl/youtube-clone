import Link from "next/link";
import styles from "./nav.module.css";

export function SiteNav() {
  return (
    <nav className={styles.nav}>
      <Link href="/">Home</Link>
      <Link href="/login">Login</Link>
      <Link href="/upload">Upload</Link>
      <Link href="/my-videos">My videos</Link>
    </nav>
  );
}
