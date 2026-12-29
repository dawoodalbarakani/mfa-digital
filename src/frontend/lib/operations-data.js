/** @typedef {{id:string,primary:string,secondary:string,meta:string,status:string,href:string}} ResourceRow */
/** @param {unknown} value @returns {{items:unknown[],page:number,pageSize:number,total:number}} */
export function normalizePage(value){
 if(!value||typeof value!=="object")return {items:[],page:1,pageSize:20,total:0};
 const source=/** @type {{items?:unknown[],page?:number,pageSize?:number,total?:number,totalCount?:number}} */(value);
 const page=typeof source.page==="number"&&Number.isInteger(source.page)?source.page:1;
 const pageSize=typeof source.pageSize==="number"&&Number.isInteger(source.pageSize)?source.pageSize:20;
 const total=typeof source.total==="number"&&Number.isInteger(source.total)?source.total:
   typeof source.totalCount==="number"&&Number.isInteger(source.totalCount)?source.totalCount:0;
 return {items:Array.isArray(source.items)?source.items:[],page,pageSize,total};
}
/** @param {string} status */
export function statusLabel(status){
 const labels={Submitted:"مُقدّم",UnderReview:"قيد المراجعة",AwaitingDocuments:"بانتظار المستندات",Approved:"موافق عليه",Rejected:"مرفوض",Cancelled:"ملغي",Completed:"مكتمل",Open:"مفتوح",Assigned:"تم الإسناد",InReview:"قيد الدراسة",Closed:"مغلق",Active:"نشط",Archived:"مؤرشف"};
 return labels[status]??status;
}
/** @param {ResourceRow[]} rows @param {string} query */
export function filterResourceRows(rows,query){
 const term=query.trim().toLocaleLowerCase();if(!term)return rows;
 return rows.filter(row=>[row.primary,row.secondary,row.meta,statusLabel(row.status)].join(" ").toLocaleLowerCase().includes(term));
}
