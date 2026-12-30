import {cookies} from "next/headers";
import {NextResponse} from "next/server";
export async function proxyOperations(request:Request,path:string,method="GET"){
 const access=(await cookies()).get("mfa_access")?.value;
 if(!access)return NextResponse.json({message:"يلزم تسجيل الدخول."},{status:401});
 const base=process.env.MFA_API_BASE_URL;
 if(!base)return NextResponse.json({message:"لم يتم إعداد عنوان API."},{status:503});
 const url=new URL(path,base);
 if(method==="GET")url.search=new URL(request.url).search;
 const body=method==="GET"||method==="DELETE"?undefined:await request.text();
 const upstream=await fetch(url,{method,headers:{authorization:`Bearer ${access}`,...(body?{"content-type":"application/json"}:{})},body,cache:"no-store"}).catch(()=>null);
 if(!upstream)return NextResponse.json({message:"تعذر الاتصال بالخدمة."},{status:502});
 return new NextResponse(upstream.status===204?null:await upstream.text(),{status:upstream.status,headers:{"content-type":upstream.headers.get("content-type")??"application/json"}});
}
