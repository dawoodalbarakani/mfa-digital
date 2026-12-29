import type { Metadata } from "next";
import "./globals.css";
export const metadata: Metadata = { title: "MFA Digital | منصة الخدمات الدبلوماسية", description: "نموذج تخطيطي مستقل لإدارة الخدمات والعمليات القنصلية." };
export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) { return <html lang="ar" dir="rtl"><body>{children}</body></html>; }
