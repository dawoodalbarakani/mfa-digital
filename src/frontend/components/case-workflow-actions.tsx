"use client";

import {useRouter} from "next/navigation";
import {useState} from "react";

type Props={caseId:string;status:string;assignedUserId:string|null};
async function post(path:string,payload:unknown){
 const response=await fetch(path,{method:"POST",headers:{"content-type":"application/json"},body:JSON.stringify(payload)});
 const body=await response.json().catch(()=>null);
 if(!response.ok)throw new Error(body?.message??body?.title??"تعذر تنفيذ الإجراء. تحقق من الصلاحيات وحالة الملف.");
 return body;
}
export function CaseWorkflowActions({caseId,status,assignedUserId}:Props){
 const router=useRouter();
 const [userId,setUserId]=useState(assignedUserId??"");
 const [outcome,setOutcome]=useState("ContinueReview");
 const [reviewNotes,setReviewNotes]=useState("");
 const [decision,setDecision]=useState("Approved");
 const [decisionNotes,setDecisionNotes]=useState("");
 const [busy,setBusy]=useState(false);
 const [error,setError]=useState("");
 const [success,setSuccess]=useState("");
 const canAssign=status==="Open"||status==="Assigned";
 const canReview=["Assigned","InReview","AwaitingDocuments"].includes(status);
 const canDecide=status==="InReview";
 const canClose=status==="Approved"||status==="Rejected";
 async function run(label:string,path:string,payload:unknown){
  setBusy(true);setError("");setSuccess("");
  try{await post(path,payload);setSuccess(label);router.refresh();}
  catch(e){setError(e instanceof Error?e.message:"حدث خطأ غير متوقع.");}
  finally{setBusy(false);}
 }
 return <section className="mt-5 rounded-2xl border border-[var(--border)] bg-[#111c2d] p-5">
  <div><h2 className="font-bold">إجراءات سير العمل</h2><p className="mt-1 text-xs text-[var(--muted-foreground)]">تُطبّق الصلاحيات وقواعد الانتقال نهائياً في واجهة API.</p></div>
  {error&&<p role="alert" className="mt-4 rounded-xl border border-rose-400/30 bg-rose-400/10 p-3 text-sm text-rose-200">{error}</p>}
  {success&&<p role="status" className="mt-4 rounded-xl border border-emerald-400/20 bg-emerald-400/10 p-3 text-sm text-emerald-200">{success}</p>}
  <div className="mt-5 grid gap-5 lg:grid-cols-2">
   {canAssign&&<div className="space-y-3 rounded-xl border border-[var(--border)] p-4"><h3 className="text-sm font-semibold">إسناد الملف</h3><label className="block text-xs text-[var(--muted-foreground)]">معرّف المستخدم المصرّح له</label><input value={userId} onChange={e=>setUserId(e.target.value)} placeholder="UUID" dir="ltr" className="h-10 w-full rounded-lg border border-[var(--border)] bg-[#0b1524] px-3 text-sm"/><button disabled={busy||!userId.trim()} onClick={()=>void run("تم إرسال طلب الإسناد.","/api/operations/consular-cases/"+caseId+"/assignments",{userId})} className="rounded-lg bg-[var(--primary)] px-4 py-2 text-sm font-semibold text-[#06201e] disabled:opacity-50">{busy?"جارٍ التنفيذ...":"إسناد / إعادة إسناد"}</button></div>}
   {canReview&&<div className="space-y-3 rounded-xl border border-[var(--border)] p-4"><h3 className="text-sm font-semibold">تسجيل المراجعة</h3><label className="block text-xs text-[var(--muted-foreground)]">نتيجة المراجعة</label><select value={outcome} onChange={e=>setOutcome(e.target.value)} className="h-10 w-full rounded-lg border border-[var(--border)] bg-[#0b1524] px-3 text-sm"><option value="ContinueReview">استمرار المراجعة</option><option value="RequestDocuments">طلب مستندات</option><option value="RecommendApproval">التوصية بالموافقة</option><option value="RecommendRejection">التوصية بالرفض</option></select><textarea value={reviewNotes} onChange={e=>setReviewNotes(e.target.value)} placeholder="ملاحظات المراجعة" rows={3} maxLength={4000} className="w-full rounded-lg border border-[var(--border)] bg-[#0b1524] p-3 text-sm"/><button disabled={busy||!reviewNotes.trim()} onClick={()=>void run("تم تسجيل المراجعة.","/api/operations/consular-cases/"+caseId+"/reviews",{outcome,notes:reviewNotes})} className="rounded-lg bg-[var(--primary)] px-4 py-2 text-sm font-semibold text-[#06201e] disabled:opacity-50">تسجيل المراجعة</button></div>}
   {canDecide&&<div className="space-y-3 rounded-xl border border-[var(--border)] p-4"><h3 className="text-sm font-semibold">القرار النهائي</h3><label className="block text-xs text-[var(--muted-foreground)]">القرار</label><select value={decision} onChange={e=>setDecision(e.target.value)} className="h-10 w-full rounded-lg border border-[var(--border)] bg-[#0b1524] px-3 text-sm"><option value="Approved">موافقة</option><option value="Rejected">رفض</option></select><textarea value={decisionNotes} onChange={e=>setDecisionNotes(e.target.value)} placeholder="أسباب القرار" rows={3} maxLength={4000} className="w-full rounded-lg border border-[var(--border)] bg-[#0b1524] p-3 text-sm"/><button disabled={busy||!decisionNotes.trim()} onClick={()=>void run("تم إرسال القرار النهائي.","/api/operations/consular-cases/"+caseId+"/decisions",{decision,notes:decisionNotes})} className="rounded-lg bg-[var(--primary)] px-4 py-2 text-sm font-semibold text-[#06201e] disabled:opacity-50">اعتماد القرار</button></div>}
   {canClose&&<div className="space-y-3 rounded-xl border border-[var(--border)] p-4"><h3 className="text-sm font-semibold">إغلاق الملف</h3><p className="text-xs text-[var(--muted-foreground)]">يُتاح الإغلاق بعد تسجيل قرار نهائي.</p><button disabled={busy} onClick={()=>void run("تم إرسال طلب إغلاق الملف.","/api/operations/consular-cases/"+caseId+"/close",{})} className="rounded-lg border border-[var(--border)] px-4 py-2 text-sm disabled:opacity-50">إغلاق الملف</button></div>}
  </div>
 </section>;
}
