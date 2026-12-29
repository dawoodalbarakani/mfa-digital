"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import {
  Activity, ArrowDownLeft, ArrowUpLeft, Bell, BriefcaseBusiness, Building2,
  CalendarDays, CheckCheck, ChevronDown, Clock3, FileCheck2,
  FileText, Globe2, LayoutDashboard, MoreHorizontal, Search, Settings2,
  ShieldCheck, X, Menu
} from "lucide-react";
import { Card } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";

type Locale = "ar" | "en";
const copy = {
  ar: {
    product: "MFA Digital", eyebrow: "منصة تخطيط العمليات الدبلوماسية والقنصلية",
    prototype: "بيئة تجريبية · بيانات اصطناعية", dashboard: "نظرة عامة",
    requests: "طلبات الخدمات", cases: "المعاملات القنصلية", missions: "البعثات",
    notifications: "صندوق الإشعارات", audit: "سجل التدقيق", settings: "الإعدادات",
    search: "ابحث في المنصة", overview: "ملخص العمليات", today: "اليوم",
    totalRequests: "طلبات الخدمات", openCases: "المعاملات المفتوحة",
    atRisk: "تقترب من تجاوز SLA", delivered: "إشعارات معالجة",
    workload: "حالة سير العمل", recent: "أحدث الطلبات", viewAll: "عرض الكل",
    request: "رقم الطلب", service: "الخدمة", mission: "البعثة", status: "الحالة",
    updated: "آخر تحديث", pending: "قيد المراجعة", inProgress: "قيد الإجراء",
    completed: "مكتمل", queue: "قائمة المتابعة", queueHint: "عناصر تحتاج إلى انتباه الفريق",
    slaHint: "متابعة المواعيد التشغيلية", notificationsTitle: "صندوق الإشعارات",
    notificationsHint: "تسليم تجريبي دون إرسال خارجي", pendingDelivery: "بانتظار المعالجة",
    retry: "إعادة المحاولة", dead: "رسائل معطلة", healthy: "جميع الأنظمة التجريبية تعمل",
    scope: "النطاق التشغيلي", allMissions: "كل البعثات", user: "مدير النظام",
    role: "إدارة المنصة", disclaimer: "نموذج تخطيطي مستقل، وليس خدمة حكومية رسمية أو ممثلاً لأي جهة حكومية.",
    open: "مفتوح", assigned: "محال", overdue: "متأخر", viewQueue: "فتح قائمة المتابعة",
    welcome: "مرحباً بعودتك", searchEmpty: "لا توجد نتائج مطابقة"
  },
  en: {
    product: "MFA Digital", eyebrow: "Diplomatic & consular operations planning",
    prototype: "Prototype · Synthetic data", dashboard: "Overview",
    requests: "Service requests", cases: "Consular cases", missions: "Missions",
    notifications: "Notification outbox", audit: "Audit trail", settings: "Settings",
    search: "Search the platform", overview: "Operations overview", today: "Today",
    totalRequests: "Service requests", openCases: "Open cases",
    atRisk: "Approaching SLA", delivered: "Notifications processed",
    workload: "Workflow health", recent: "Recent requests", viewAll: "View all",
    request: "Request ID", service: "Service", mission: "Mission", status: "Status",
    updated: "Last updated", pending: "Under review", inProgress: "In progress",
    completed: "Completed", queue: "Attention queue", queueHint: "Items that need team attention",
    slaHint: "Operational due-date monitoring", notificationsTitle: "Notification outbox",
    notificationsHint: "Sandbox delivery; no external sends", pendingDelivery: "Pending",
    retry: "Retry scheduled", dead: "Dead letters", healthy: "All prototype systems operational",
    scope: "Operational scope", allMissions: "All missions", user: "System administrator",
    role: "Platform administration", disclaimer: "Independent planning prototype; not an official government service or representative.",
    open: "Open", assigned: "Assigned", overdue: "Overdue", viewQueue: "Open attention queue",
    welcome: "Welcome back", searchEmpty: "No matching requests"
  }
} as const;

const requests = [
  { id: "SR-2026-0184", service: "تصديق وثيقة", serviceEn: "Document attestation", mission: "القاهرة", missionEn: "Cairo", status: "pending", time: "منذ 12 دقيقة" },
  { id: "SR-2026-0183", service: "إصدار وثيقة قنصلية", serviceEn: "Consular document", mission: "الرياض", missionEn: "Riyadh", status: "inProgress", time: "منذ 34 دقيقة" },
  { id: "SR-2026-0182", service: "وكالة عامة", serviceEn: "Power of attorney", mission: "عمّان", missionEn: "Amman", status: "completed", time: "منذ ساعة" },
  { id: "SR-2026-0181", service: "خدمات الأحوال المدنية", serviceEn: "Civil status service", mission: "القاهرة", missionEn: "Cairo", status: "pending", time: "منذ ساعتين" }
];

function MetricCard({ label, value, delta, icon: Icon, accent }: {
  label: string; value: string; delta: string; icon: typeof FileText; accent: string
}) {
  return <Card className="metric-card">
    <div className="metric-top"><span className="metric-icon" style={{ color: accent }}><Icon size={19}/></span><span className="metric-delta"><ArrowUpLeft size={13}/>{delta}</span></div>
    <div className="metric-value">{value}</div><div className="metric-label">{label}</div>
  </Card>;
}

export default function DashboardPage() {
  const [locale, setLocale] = useState<Locale>("ar");
  const [navOpen, setNavOpen] = useState(false);
  const [query, setQuery] = useState("");
  const t = copy[locale];
  const isArabic = locale === "ar";
  const visibleRequests = useMemo(() => requests.filter(item =>
    [item.id, item.service, item.serviceEn, item.mission, item.missionEn].join(" ").toLowerCase().includes(query.toLowerCase())
  ), [query]);
  const nav = [
    { label: t.dashboard, icon: LayoutDashboard, href: "/" , active: true },
    { label: t.requests, icon: FileText, href: "/requests" },
    { label: t.cases, icon: BriefcaseBusiness, href: "/cases" },
    { label: t.missions, icon: Building2, href: "/missions" },
    { label: t.notifications, icon: Bell, href: "/notifications" },
    { label: t.audit, icon: ShieldCheck, href: "/audit" },
  ];
  const statusLabel = (status: string) => status === "pending" ? t.pending : status === "inProgress" ? t.inProgress : t.completed;
  return <main dir={isArabic ? "rtl" : "ltr"} lang={locale} className="app-shell">
    <aside className={`sidebar ${navOpen ? "sidebar-open" : ""}`}>
      <div className="brand"><div className="brand-mark"><Globe2 size={21}/></div><div><strong>{t.product}</strong><small>{t.eyebrow}</small></div><button className="mobile-close" onClick={() => setNavOpen(false)} aria-label="Close navigation"><X size={18}/></button></div>
      <div className="prototype-tag"><span className="pulse-dot"/>{t.prototype}</div>
      <div className="nav-caption">{isArabic ? "مساحة العمل" : "WORKSPACE"}</div>
      <nav className="nav-list" aria-label={isArabic ? "التنقل الرئيسي" : "Main navigation"}>{nav.map(item => <Link key={item.label} href={item.href} className={`nav-item ${item.active ? "active" : ""}`} aria-current={item.active ? "page" : undefined}><item.icon size={18}/><span>{item.label}</span>{item.active && <span className="nav-indicator"/>}</Link>)}</nav>
      <div className="sidebar-bottom"><Link href="/settings" className="nav-item"><Settings2 size={18}/><span>{t.settings}</span></Link><div className="profile"><div className="avatar">م</div><div className="profile-copy"><strong>{t.user}</strong><small>{t.role}</small></div><MoreHorizontal size={18}/></div></div>
    </aside>
    {navOpen && <button className="mobile-scrim" onClick={() => setNavOpen(false)} aria-label="Close menu"/>}
    <section className="main-panel">
      <header className="topbar">
        <div className="topbar-start"><button className="mobile-menu" onClick={() => setNavOpen(true)} aria-label="Open navigation"><Menu size={20}/></button><div className="breadcrumb">{t.dashboard}<span>/</span><strong>{t.overview}</strong></div></div>
        <div className="topbar-actions"><label className="searchbox"><Search size={16}/><input value={query} onChange={e => setQuery(e.target.value)} placeholder={t.search} aria-label={t.search}/><kbd>⌘ K</kbd></label><Link href="/notifications" className="icon-button notification-button" aria-label="Notifications"><Bell size={18}/><i/></Link><span className="topbar-divider"/><button className="locale-button" onClick={() => setLocale(isArabic ? "en" : "ar")}><Globe2 size={16}/>{isArabic ? "EN" : "عربي"}<ChevronDown size={13}/></button></div>
      </header>
      <div className="content">
        <div className="page-heading"><div><div className="eyebrow">{t.today} · 30 ديسمبر 2026</div><h1>{t.welcome}</h1><p>{t.overview} <span className="heading-dot"/> {t.scope}: {t.allMissions}</p></div><span className="primary-button date-label"><CalendarDays size={16}/>{t.today}</span></div>
        <div className="metrics-grid">
          <MetricCard label={t.totalRequests} value="1,284" delta="+12.8%" icon={FileText} accent="#65cdbd"/>
          <MetricCard label={t.openCases} value="386" delta="+4.2%" icon={BriefcaseBusiness} accent="#8eb8f0"/>
          <MetricCard label={t.atRisk} value="24" delta="−2.4%" icon={Clock3} accent="#e8b96e"/>
          <MetricCard label={t.delivered} value="942" delta="+8.1%" icon={CheckCheck} accent="#a99af0"/>
        </div>
        <div className="dashboard-grid">
          <section className="panel requests-panel"><div className="panel-heading"><div><h2>{t.recent}</h2><p>{t.queueHint}</p></div><Link href="/requests" className="text-action">{t.viewAll}<ArrowDownLeft size={15}/></Link></div>
            <div className="table-wrap"><table><thead><tr><th>{t.request}</th><th>{t.service}</th><th>{t.mission}</th><th>{t.status}</th><th>{t.updated}</th></tr></thead><tbody>{visibleRequests.map(item => <tr key={item.id}><td className="request-id" dir="ltr">{item.id}</td><td>{isArabic ? item.service : item.serviceEn}</td><td>{isArabic ? item.mission : item.missionEn}</td><td><Badge variant={item.status === "pending" ? "warning" : item.status === "inProgress" ? "info" : "success"} className="status-pill"><i/>{statusLabel(item.status)}</Badge></td><td className="muted-cell">{item.time}</td></tr>)}</tbody></table>{visibleRequests.length === 0 && <div className="empty-state">{t.searchEmpty}</div>}</div>
          </section>
          <section className="panel workflow-panel"><div className="panel-heading"><div><h2>{t.workload}</h2><p>{t.slaHint}</p></div><button className="icon-button" aria-label="More workflow details"><MoreHorizontal size={18}/></button></div>
            <div className="workflow-total"><strong>1,670</strong><span>{isArabic ? "إجمالي العناصر النشطة" : "Total active items"}</span></div>
            <div className="bar-stack" aria-label="Workflow distribution"><span style={{width:"48%",background:"#58c8b5"}}/><span style={{width:"29%",background:"#789ed2"}}/><span style={{width:"15%",background:"#d5a65e"}}/><span style={{width:"8%",background:"#a18be3"}}/></div>
            <div className="legend"><div><i style={{background:"#58c8b5"}}/><span>{t.completed}</span><strong>48%</strong></div><div><i style={{background:"#789ed2"}}/><span>{t.inProgress}</span><strong>29%</strong></div><div><i style={{background:"#d5a65e"}}/><span>{t.pending}</span><strong>15%</strong></div><div><i style={{background:"#a18be3"}}/><span>{t.overdue}</span><strong>8%</strong></div></div>
            <div className="panel-footnote"><Activity size={15}/>{t.healthy}</div>
          </section>
        </div>
        <div className="lower-grid">
          <section className="panel attention-panel"><div className="panel-heading"><div><h2>{t.queue}</h2><p>{t.queueHint}</p></div><span className="count-badge">08</span></div><div className="attention-row"><span className="attention-icon amber"><Clock3 size={17}/></span><div><strong>{isArabic ? "طلبات تجاوزت 80% من SLA" : "Requests nearing SLA threshold"}</strong><small>{isArabic ? "8 عناصر تحتاج إلى متابعة" : "8 items need follow-up"}</small></div><span className="attention-number">08</span></div><div className="attention-row"><span className="attention-icon blue"><FileCheck2 size={17}/></span><div><strong>{isArabic ? "معاملات بانتظار قرار المشرف" : "Cases awaiting supervisor decision"}</strong><small>{isArabic ? "5 معاملات في قائمة الانتظار" : "5 cases in the queue"}</small></div><span className="attention-number">05</span></div><Link href="/requests?filter=attention" className="secondary-button">{t.viewQueue}<ArrowDownLeft size={15}/></Link></section>
          <section className="panel outbox-panel"><div className="panel-heading"><div><h2>{t.notificationsTitle}</h2><p>{t.notificationsHint}</p></div><span className="fake-label">FAKE PROVIDER</span></div><div className="outbox-stats"><div><span className="outbox-dot pending-dot"/><small>{t.pendingDelivery}</small><strong>12</strong></div><div><span className="outbox-dot retry-dot"/><small>{t.retry}</small><strong>03</strong></div><div><span className="outbox-dot dead-dot"/><small>{t.dead}</small><strong>01</strong></div></div><div className="outbox-footer"><span><span className="pulse-dot"/>{isArabic ? "معالج الخلفية · بيانات تجريبية" : "Background worker · sandbox data"}</span><Link href="/notifications" className="text-action">{t.viewAll}<ArrowDownLeft size={14}/></Link></div></section>
        </div>
        <footer className="footer"><span>{t.disclaimer}</span><span>© 2026 MFA Digital · Planning Prototype</span></footer>
      </div>
    </section>
  </main>;
}
