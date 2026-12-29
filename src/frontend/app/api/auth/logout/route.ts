import { cookies } from "next/headers";
import { NextResponse } from "next/server";
export async function POST(){const jar=await cookies();const access=jar.get("mfa_access")?.value;const base=process.env.MFA_API_BASE_URL;if(access&&base)await fetch(new URL("/api/v1/identity/logout",base),{method:"POST",headers:{authorization:`Bearer ${access}`},cache:"no-store"}).catch(()=>undefined);const response=NextResponse.json({ok:true});response.cookies.delete("mfa_access");response.cookies.delete("mfa_refresh");return response;}
