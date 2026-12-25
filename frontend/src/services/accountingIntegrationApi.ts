import { apiRequest } from './api';
export type AccountMapping = { id?:string; sourceCode:string; sourceName:string; targetAccountCode:string; targetAccountName:string; entrySide:'Debit'|'Credit'; isActive:boolean };
export type IntegrationBatch = { id:string; year:number; month:number; currency:string; status:number; externalReference?:string; responseSummary?:string; createdAtUtc:string; idempotencyKey:string };
export const accountingIntegrationApi = {
  mappings: () => apiRequest<AccountMapping[]>('/accounting-integration/mappings'),
  saveMappings: (items:AccountMapping[]) => apiRequest<AccountMapping[]>('/accounting-integration/mappings',{method:'PUT',body:JSON.stringify(items)}),
  prepare: (year:number,month:number) => apiRequest<{id:string;year:number;month:number;currency:string;status:number;totalDebit:number;totalCredit:number;entryCount:number;idempotencyKey:string}>('/accounting-integration/batches/prepare',{method:'POST',body:JSON.stringify({year,month})}),
  batches: () => apiRequest<IntegrationBatch[]>('/accounting-integration/batches')
};
