const BASE=import.meta.env.VITE_API_BASE_URL??'https://localhost:7001/api/v1';
function auth():Record<string,string>{try{const s=JSON.parse(localStorage.getItem('ashkan.session')??'null');return s?.accessToken?{Authorization:`Bearer ${s.accessToken}`}:{}}catch{return {}}}
async function request<T>(path:string,init?:RequestInit):Promise<T>{const r=await fetch(`${BASE}${path}`,{...init,headers:{'Content-Type':'application/json',...auth(),...init?.headers}});if(!r.ok)throw new Error((await r.text())||`HTTP ${r.status}`);if(r.status===204)return undefined as T;return r.json() as Promise<T>}
export type ComponentKind='Earning'|'Deduction';
export type ComponentBasis='FixedAmount'|'PercentageOfBaseSalary';
export type PayrollStatus='Draft'|'Calculated'|'PendingApproval'|'Approved'|'Paid'|'Closed'|'Cancelled';
export interface PayComponentDto{id:string;code:string;name:string;kind:ComponentKind;basis:ComponentBasis;amount:number;isTaxable:boolean;isActive:boolean;effectiveFrom:string;effectiveTo?:string}
export interface PayrollRunDto{id:string;year:number;month:number;currency:string;jurisdictionCode?:string;status:PayrollStatus;employeeCount:number;totalEarnings:number;totalDeductions:number;totalNetPay:number;createdAtUtc:string;calculatedAtUtc?:string;approvedAtUtc?:string}
export interface PayrollLineDto{id:string;employeeId:string;employeeName:string;baseSalary:number;earnings:number;deductions:number;grossPay:number;netPay:number;taxableIncome:number;incomeTax:number;employeeInsurance:number;employerInsurance:number;currency:string;items:Array<{componentCode:string;componentName:string;kind:ComponentKind;amount:number;isTaxable:boolean}>}
export interface TaxRuleDto{id:string;jurisdictionCode:string;code:string;name:string;ratePercent:number;monthlyTaxableCap?:number;monthlyAllowance:number;effectiveFrom:string;effectiveTo?:string;isActive:boolean}
export interface InsuranceRuleDto{id:string;jurisdictionCode:string;code:string;name:string;employeeRatePercent:number;employerRatePercent:number;monthlyContributionCap?:number;effectiveFrom:string;effectiveTo?:string;isActive:boolean}
export interface PayrollAnalyticsDto{
 runCount:number;employeeCount:number;totalGross:number;totalDeductions:number;totalNet:number;currencies:string[];
 monthly:Array<{year:number;month:number;currency:string;gross:number;net:number;employees:number}>;
 statuses:Array<{status:string;count:number}>;
 latestRunDepartments:Array<{department:string;employeeCount:number;grossPay:number;netPay:number;deductions:number}>;
}
export const payrollApi={
 components:()=>request<PayComponentDto[]>('/payroll/components'),
 createComponent:(body:Omit<PayComponentDto,'id'|'isActive'>)=>request<PayComponentDto>('/payroll/components',{method:'POST',body:JSON.stringify(body)}),
 assignComponent:(body:{employeeId:string;payComponentId:string;overrideAmount?:number;effectiveFrom:string;effectiveTo?:string})=>request<{id:string}>('/payroll/employee-components',{method:'POST',body:JSON.stringify(body)}),
 taxRules:(jurisdiction?:string)=>request<TaxRuleDto[]>(`/payroll/tax-rules${jurisdiction?`?jurisdiction=${encodeURIComponent(jurisdiction)}`:''}`),
 createTaxRule:(body:Omit<TaxRuleDto,'id'|'isActive'>)=>request<TaxRuleDto>('/payroll/tax-rules',{method:'POST',body:JSON.stringify(body)}),
 insuranceRules:(jurisdiction?:string)=>request<InsuranceRuleDto[]>(`/payroll/insurance-rules${jurisdiction?`?jurisdiction=${encodeURIComponent(jurisdiction)}`:''}`),
 createInsuranceRule:(body:Omit<InsuranceRuleDto,'id'|'isActive'>)=>request<InsuranceRuleDto>('/payroll/insurance-rules',{method:'POST',body:JSON.stringify(body)}),
 analytics:(year?:number,currency?:string)=>request<PayrollAnalyticsDto>(`/payroll/analytics${year?`?year=${year}`:''}${currency?`${year?'&':'?'}currency=${encodeURIComponent(currency)}`:''}`),
 runs:()=>request<PayrollRunDto[]>('/payroll/runs'),
 createRun:(year:number,month:number,currency='IRR',jurisdictionCode='GEN')=>request<{id:string;status:PayrollStatus}>('/payroll/runs',{method:'POST',body:JSON.stringify({year,month,currency,jurisdictionCode})}),
 calculate:(id:string)=>request<{id:string;employeeCount:number;totalEarnings:number;totalDeductions:number;totalNetPay:number;status:PayrollStatus}>(`/payroll/runs/${id}/calculate`,{method:'POST'}),
 submit:(id:string)=>request<void>(`/payroll/runs/${id}/submit`,{method:'POST'}),
 approve:(id:string)=>request<void>(`/payroll/runs/${id}/approve`,{method:'POST'}),
 markPaid:(id:string)=>request<void>(`/payroll/runs/${id}/mark-paid`,{method:'POST'}),
 close:(id:string)=>request<void>(`/payroll/runs/${id}/close`,{method:'POST'}),
 adjustments:(year:number,month:number)=>request<Array<{id:string;employeeId:string;employeeName:string;kind:ComponentKind;code:string;description:string;amount:number;isTaxable:boolean}>>(`/payroll/adjustments?year=${year}&month=${month}`),
 createAdjustment:(body:{employeeId:string;year:number;month:number;kind:ComponentKind;code:string;description:string;amount:number;isTaxable:boolean})=>request<{id:string}>('/payroll/adjustments',{method:'POST',body:JSON.stringify(body)}),
 details:(id:string)=>request<PayrollRunDto&{lines:PayrollLineDto[]}>(`/payroll/runs/${id}`)
};

export interface PayrollReportDto {
 year:number; month:number; currency?:string; generatedAtUtc:string; employeeCount:number;
 totalGross:number; totalDeductions:number; totalNet:number; totalIncomeTax:number;
 totalEmployeeInsurance:number; totalEmployerInsurance:number;
 departments:Array<{department:string;employees:number;gross:number;net:number}>;
 rows:Array<{id:string;employeeNumber:string;employeeName:string;department:string;currency:string;baseSalary:number;earnings:number;grossPay:number;taxableIncome:number;incomeTax:number;employeeInsurance:number;employerInsurance:number;deductions:number;netPay:number;items:Array<{componentCode:string;componentName:string;kind:string;amount:number;isTaxable:boolean}>}>;
}
export interface WorkforceReportDto {from:string;to:string;attendance:Array<{status:string;records:number;workedMinutes:number}>;leave:Array<{type:string;status:string;requests:number;days:number}>}
export const reportsApi={
 payrollDetail:(year:number,month:number,currency?:string)=>request<PayrollReportDto>(`/reports/payroll-detail?year=${year}&month=${month}${currency?`&currency=${encodeURIComponent(currency)}`:''}`),
 workforce:(from:string,to:string)=>request<WorkforceReportDto>(`/reports/workforce?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`),
 accountingJournal:(year:number,month:number,currency:string)=>fetch(`${BASE}/reports/accounting-journal?year=${year}&month=${month}&currency=${encodeURIComponent(currency)}`,{headers:{...auth()}}).then(async response=>{if(!response.ok)throw new Error((await response.text())||`HTTP ${response.status}`);return response.blob();})
};
