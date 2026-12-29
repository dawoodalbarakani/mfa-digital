import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "MFA Digital | Operations",
  description: "Independent bilingual diplomatic and consular operations planning prototype.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return <html lang="ar" dir="rtl"><body>{children}</body></html>;
}
