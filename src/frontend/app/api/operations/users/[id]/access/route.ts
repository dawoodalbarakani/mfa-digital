import {proxyOperations} from "@/lib/operations-proxy";
export async function PUT(request:Request,{params}:{params:Promise<{id:string}>}){const{id}=await params;if(!/^[0-9a-f-]{36}$/i.test(id))return Response.json({message:"معرّف غير صالح."},{status:400});return proxyOperations(request,`/api/v1/identity/users/${id}/access`,"PUT");}
