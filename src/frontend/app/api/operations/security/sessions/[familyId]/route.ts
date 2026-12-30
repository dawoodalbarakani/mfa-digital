import {proxyOperations} from "@/lib/operations-proxy";
export async function DELETE(request:Request,{params}:{params:Promise<{familyId:string}>}){const{familyId}=await params;if(!/^[0-9a-f-]{36}$/i.test(familyId))return Response.json({message:"معرّف جلسة غير صالح."},{status:400});return proxyOperations(request,`/api/v1/identity/sessions/${familyId}`,"DELETE");}
