import {proxyOperations} from "@/lib/operations-proxy";
export async function POST(request:Request){return proxyOperations(request,"/api/v1/identity/mfa/enable","POST");}
