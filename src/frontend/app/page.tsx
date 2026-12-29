import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { LoginForm } from "@/components/login-form";
export default async function HomePage(){if((await cookies()).has("mfa_access"))redirect("/dashboard");return <LoginForm/>;}
