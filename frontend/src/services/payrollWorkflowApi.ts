import { apiRequest } from './api';
export type ApprovalStep = { id:string; sequence:number; requiredRole:string; status:'Pending'|'Approved'|'Rejected'|'Skipped'; actionedAtUtc?:string; comment?:string };
export const payrollWorkflowApi = {
  start:(runId:string)=>apiRequest<ApprovalStep[]>(`/payroll-workflow/${runId}/start`,{method:'POST'}),
  get:(runId:string)=>apiRequest<ApprovalStep[]>(`/payroll-workflow/${runId}`),
  approve:(stepId:string,comment?:string)=>apiRequest<ApprovalStep[]>(`/payroll-workflow/steps/${stepId}/approve`,{method:'POST',body:JSON.stringify({comment})}),
  reject:(stepId:string,comment?:string)=>apiRequest<ApprovalStep[]>(`/payroll-workflow/steps/${stepId}/reject`,{method:'POST',body:JSON.stringify({comment})})
};
