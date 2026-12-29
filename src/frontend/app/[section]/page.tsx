import Link from "next/link";
import { ArrowRight, Construction, Globe2 } from "lucide-react";
import { notFound } from "next/navigation";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";

const modules = {
  requests: { title: "طلبات الخدمات", subtitle: "إدارة قائمة الطلبات ومتابعة مراحل المعالجة." },
  cases: { title: "المعاملات القنصلية", subtitle: "متابعة الملفات والإحالات والمراجعات والقرارات." },
  missions: { title: "البعثات", subtitle: "دليل البعثات ونطاقات الوصول التنظيمية." },
  notifications: { title: "صندوق الإشعارات", subtitle: "مراقبة الرسائل ومحاولات التسليم وإعادة المحاولة." },
  audit: { title: "سجل التدقيق", subtitle: "مراجعة الأنشطة التشغيلية وسجل الإجراءات." },
  settings: { title: "الإعدادات", subtitle: "تهيئة المنصة والسياسات التشغيلية." }
} as const;

export function generateStaticParams() {
  return Object.keys(modules).map(section => ({ section }));
}

export default async function ModulePage({ params }: { params: Promise<{ section: string }> }) {
  const { section } = await params;
  if (!Object.hasOwn(modules, section)) notFound();
  const moduleInfo = modules[section as keyof typeof modules];

  return <main dir="rtl" lang="ar" className="min-h-screen bg-[#08131f] px-5 py-10 text-slate-100 sm:px-8">
    <div className="mx-auto max-w-4xl">
      <div className="mb-8 flex items-center justify-between">
        <Link href="/" className="inline-flex items-center gap-2 text-sm text-teal-300 hover:text-teal-200">
          <ArrowRight size={17}/> العودة إلى لوحة العمليات
        </Link>
        <span className="inline-flex items-center gap-2 rounded-full border border-amber-300/20 bg-amber-300/5 px-3 py-1.5 text-xs text-amber-200">
          <Globe2 size={14}/> نموذج تخطيطي
        </span>
      </div>
      <Card className="border-slate-800 bg-[#102235] p-7 sm:p-10">
        <div className="mb-5 grid h-12 w-12 place-items-center rounded-xl bg-teal-400/10 text-teal-300">
          <Construction size={23}/>
        </div>
        <p className="mb-2 text-xs tracking-wide text-teal-300">MFA DIGITAL · MODULE PREVIEW</p>
        <h1 className="mb-3 text-2xl font-semibold">{moduleInfo.title}</h1>
        <p className="max-w-2xl text-sm leading-7 text-slate-300">{moduleInfo.subtitle}</p>
        <div className="mt-7 rounded-lg border border-slate-700/70 bg-slate-950/40 p-4 text-sm leading-7 text-slate-400">
          هذه الشاشة ضمن التأسيس البصري فقط. سيتم ربطها بعقود ASP.NET Core API وبيانات PostgreSQL بعد استكمال المصادقة وتكامل الواجهات واختبارات الصلاحيات. لا تعرض هذه النسخة بيانات تشغيلية حقيقية.
        </div>
        <Button asChild variant="secondary" className="mt-7">
          <Link href="/">العودة إلى النظرة العامة</Link>
        </Button>
      </Card>
    </div>
  </main>;
}
