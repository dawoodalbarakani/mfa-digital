import {OperationsFrame} from "@/components/operations-frame";
import {UserAdministration} from "@/components/user-administration";
export default function UsersPage(){return <OperationsFrame title="المستخدمون والصلاحيات" subtitle="إدارة حسابات الموظفين ونطاقات الوصول." active="/dashboard/users"><UserAdministration/></OperationsFrame>;}
