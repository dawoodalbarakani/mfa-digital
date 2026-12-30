import {proxyOperations} from "@/lib/operations-proxy";
export async function GET(request:Request){return proxyOperations(request,"/api/v1/identity/users");}
export async function POST(request:Request){return proxyOperations(request,"/api/v1/identity/users","POST");}
