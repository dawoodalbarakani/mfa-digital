/** @typedef {{id:string,primary:string,secondary:string,meta:string,status:string,href:string}} ResourceRow */
/** @param {unknown} value */
export function normalizePage(value){
 if(!value||typeof value!=="object")return {items:[],page:1,pageSize:20,total:0};
 const source=/** @type {{items?:unknown[],page?:number,pageSize?:number,total?:number,totalCount?:number}} */(value);
 return {items:Array.isArray(source.items)?source.items:[],page:Number.isInteger(source.page)?source.page:1,pageSize:Number.isInteger(source.pageSize)?source.pageSize:20,total:Number.isInteger(source.total)?source.total:Number.isInteger(source.totalCount)?source.totalCount:0};
}
/** @param {string} status */
export function statusLabel(status){
 /** @type {Record<string,string>} */
 const labels={Submitted:"مُقدّم",UnderReview:"قيد المراجعة",AwaitingDocuments:"بانتظار المستندات",Approved:"موافق عليه",Rejected:"مرفوض",Cancelled:"ملغي",Completed:"مكتمل",Open:"مفتوح",Assigned:"تم الإسناد",InReview:"قيد الدراسة",Closed:"مغلق",Active:"نشط",Archived:"مؤرشف"};
 return labels[status]??status;
}
/** @param {ResourceRow[]} rows @param {string} query */
export function filterResourceRows(rows,query){
 const term=query.trim().toLocaleLowerCase();if(!term)return rows;
 return rows.filter(row=>[row.primary,row.secondary,row.meta,statusLabel(row.status)].join(" ").toLocaleLowerCase().includes(term));
}
