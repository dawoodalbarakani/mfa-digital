import {cookies} from "next/headers";
import {NextResponse} from "next/server";

export async function POST(request:Request,context:{params:Promise<{id:string}>}){
 const access=(await cookies()).get("mfa_access")?.value;
 if(!access)return NextResponse.json({message:"يلزم تسجيل الدخول."},{status:401});
 const {id}=await context.params;
 if(!/^[0-9a-f-]{36}$/i.test(id))return NextResponse.json({message:"معرّف غير صالح."},{status:400});
 const base=process.env.MFA_API_BASE_URL;
 if(!base)return NextResponse.json({message:"لم يتم إعداد عنوان API."},{status:503});
 const payload=await request.text();
 const upstream=await fetch(new URL(`/api/v1/consular-cases/${id}/assignments`,base),{method:"POST",headers:{authorization:`Bearer ${access}`,"content-type":"application/json"},body:payload,cache:"no-store"}).catch(()=>null);
 if(!upstream)return NextResponse.json({message:"تعذر الاتصال بالخدمة."},{status:502});
 return new NextResponse(await upstream.text(),{status:upstream.status,headers:{"content-type":upstream.headers.get("content-type")??"application/json"}});
}
