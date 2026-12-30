import {proxyOperations} from "@/lib/operations-proxy";
export async function GET(request:Request){return proxyOperations(request,"/api/v1/organization-units/");}
export async function POST(request:Request){return proxyOperations(request,"/api/v1/organization-units/","POST");}
