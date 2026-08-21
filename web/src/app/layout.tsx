import { Suspense } from "react";
import type { Metadata } from "next";
import { Roboto } from "next/font/google";
import { AppShell } from "@/components/AppShell";
import "./globals.css";

const roboto = Roboto({
  subsets: ["latin"],
  weight: ["400", "500", "700"],
});

export const metadata: Metadata = {
  title: "YouTube Clone",
  description: "Side-project video platform (.NET + AWS architecture)",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en">
      <body className={roboto.className}>
        <Suspense fallback={<div>{children}</div>}>
          <AppShell>{children}</AppShell>
        </Suspense>
      </body>
    </html>
  );
}
