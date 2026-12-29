import { cookies } from "next/headers";
import { redirect } from "next/navigation";
export async function getApiData<T>(path:string):Promise<{data:T|null;error:string}>{
 const access=(await cookies()).get("mfa_access")?.value;if(!access)redirect("/");
 const base=process.env.MFA_API_BASE_URL;if(!base)return {data:null,error:"لم يتم إعداد عنوان API."};
 const response=await fetch(new URL(path,base),{headers:{authorization:`Bearer ${access}`},cache:"no-store"}).catch(()=>null);
 if(response?.status===401)redirect("/");
 if(!response||!response.ok)return {data:null,error:"تعذر تحميل البيانات. تحقق من الصلاحيات واتصال الخدمة."};
 return {data:await response.json() as T,error:""};
}
