import {cookies} from "next/headers";import {redirect} from "next/navigation";import {OperationsDashboard} from "@/components/operations-dashboard";
export default async function DashboardPage(){if(!(await cookies()).has("mfa_access"))redirect("/");return <OperationsDashboard/>;}
