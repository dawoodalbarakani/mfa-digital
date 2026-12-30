import Link from "next/link";
import {getApiData} from "@/lib/server-api";
import {normalizePage} from "@/lib/operations-data.js";
import {OperationsFrame} from "@/components/operations-frame";
import {ResourceTable,type ResourceRow} from "@/components/resource-table";

type CaseItem={id:string;caseNumber:string;missionId:string;caseType:string;status:string;assignedUserId:string|null};
type SearchParams=Promise<{page?:string;status?:string;search?:string}>;
export default async function CasesPage({searchParams}:{searchParams:SearchParams}){
 const params=await searchParams;
 const pageNumber=Math.max(1,Number(params.page)||1);
 const status=params.status?.trim()??"";
 const search=params.search?.trim()??"";
 const query=new URLSearchParams({page:String(pageNumber),pageSize:"20"});
 if(status)query.set("status",status);
 if(search)query.set("search",search);
 const result=await getApiData<unknown>(`/api/v1/consular-cases/?${query.toString()}`);
 const page=normalizePage(result.data);
 const rows=(page.items as CaseItem[]).map(x=>({id:x.id,primary:x.caseNumber,secondary:x.caseType,meta:`البعثة: ${x.missionId.slice(0,8)} · ${x.assignedUserId?"مسند":"غير مسند"}`,status:x.status,href:`/dashboard/cases/${x.id}`})) satisfies ResourceRow[];
 const pageCount=Math.max(1,Math.ceil(page.total/20));
 const href=(next:number)=>{const q=new URLSearchParams();q.set("page",String(next));if(status)q.set("status",status);if(search)q.set("search",search);return `/dashboard/cases?${q}`;};
 return <OperationsFrame title="الملفات القنصلية" subtitle="متابعة الملفات وسير المراجعة والقرارات والمستندات الوصفية." active="/dashboard/cases">
  <form className="mb-5 grid gap-3 rounded-2xl border border-[var(--border)] bg-[#111c2d] p-4 sm:grid-cols-[1fr_220px_auto]">
   <input name="search" defaultValue={search} placeholder="ابحث برقم الملف أو نوعه" className="h-10 rounded-lg border border-[var(--border)] bg-[#0b1524] px-3 text-sm"/>
   <select name="status" defaultValue={status} className="h-10 rounded-lg border border-[var(--border)] bg-[#0b1524] px-3 text-sm"><option value="">كل الحالات</option><option value="Open">مفتوح</option><option value="Assigned">مسند</option><option value="InReview">قيد المراجعة</option><option value="AwaitingDocuments">بانتظار المستندات</option><option value="Approved">موافق عليه</option><option value="Rejected">مرفوض</option><option value="Closed">مغلق</option></select>
   <button className="rounded-lg bg-[var(--primary)] px-5 py-2 text-sm font-semibold text-[#06201e]">بحث وتصفية</button>
  </form>
  {result.error?<p role="alert" className="rounded-xl border border-rose-400/30 bg-rose-400/10 p-4 text-sm text-rose-200">{result.error}</p>:<><ResourceTable rows={rows} total={page.total} emptyTitle="لا توجد ملفات قنصلية"/><div className="mt-4 flex items-center justify-between gap-3 text-sm text-[var(--muted-foreground)]"><span>صفحة {pageNumber} من {pageCount} · الإجمالي {page.total}</span><div className="flex gap-2"><Link aria-disabled={pageNumber<=1} className={pageNumber<=1?"pointer-events-none rounded-lg border border-[var(--border)] px-3 py-2 opacity-40":"rounded-lg border border-[var(--border)] px-3 py-2"} href={href(Math.max(1,pageNumber-1))}>السابق</Link><Link aria-disabled={pageNumber>=pageCount} className={pageNumber>=pageCount?"pointer-events-none rounded-lg border border-[var(--border)] px-3 py-2 opacity-40":"rounded-lg border border-[var(--border)] px-3 py-2"} href={href(Math.min(pageCount,pageNumber+1))}>التالي</Link></div></div></>}
 </OperationsFrame>;
}
