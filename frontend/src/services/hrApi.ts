import { employeeApi } from './api';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7001/api/v1';
function headers(): Record<string,string> {
  try {
    const session = JSON.parse(localStorage.getItem('ashkan.session') ?? 'null');
    return session?.accessToken ? { Authorization: `Bearer ${session.accessToken}` } : {};
  } catch { return {}; }
}
async function call<T>(path:string, init?:RequestInit):Promise<T> {
  const response=await fetch(`${API_BASE_URL}${path}`,{...init,headers:{'Content-Type':'application/json',...headers(),...init?.headers}});
  if(!response.ok) throw new Error((await response.text()) || `Request failed (${response.status})`);
  if(response.status===204)return undefined as T;
  return response.json() as Promise<T>;
}
export type ContractType='Permanent'|'FixedTerm'|'Probation'|'PartTime'|'ProjectBased';
export type ContractStatus='Draft'|'Active'|'Expired'|'Terminated';
export type AttendanceStatus='Present'|'Absent'|'Remote'|'Holiday'|'SickLeave'|'Vacation';
export type LeaveType='Annual'|'Sick'|'Unpaid'|'Parental'|'Other';
export type LeaveStatus='Pending'|'Approved'|'Rejected'|'Cancelled';
export interface ContractDto {id:string;employeeId:string;employeeName:string;contractNumber:string;type:ContractType;status:ContractStatus;startDate:string;endDate?:string;baseSalary:number;currency:string;notes?:string}
export interface AttendanceDto {id:string;employeeId:string;employeeName:string;workDate:string;checkIn?:string;checkOut?:string;breakMinutes:number;status:AttendanceStatus;notes?:string;workedMinutes:number}
export interface LeaveDto {id:string;employeeId:string;employeeName:string;type:LeaveType;startDate:string;endDate:string;requestedDays:number;reason:string;status:LeaveStatus;reviewComment?:string;createdAtUtc:string}
export const hrApi = {
  employees: employeeApi,
  contracts: {
    list:(employeeId?:string)=>call<ContractDto[]>(`/contracts${employeeId?`?employeeId=${encodeURIComponent(employeeId)}`:''}`),
    create:(payload:{employeeId:string;contractNumber:string;type:ContractType;startDate:string;endDate?:string;baseSalary:number;currency:string;notes?:string})=>call<{id:string;contractNumber:string;status:ContractStatus}>('/contracts',{method:'POST',body:JSON.stringify(payload)}),
    update:(id:string,payload:{employeeId:string;contractNumber:string;type:ContractType;startDate:string;endDate?:string;baseSalary:number;currency:string;notes?:string})=>call<void>(`/contracts/${id}`,{method:'PUT',body:JSON.stringify(payload)}),
    setStatus:(id:string,status:ContractStatus)=>call<void>(`/contracts/${id}/status`,{method:'PATCH',body:JSON.stringify({status})})
  },
  attendance: {
    list:(filters:{from?:string;to?:string;employeeId?:string}={})=>{
      const params=new URLSearchParams(Object.entries(filters).filter(([,v])=>Boolean(v)) as [string,string][]);
      return call<AttendanceDto[]>(`/attendance${params.size?`?${params}`:''}`);
    },
    create:(payload:{employeeId:string;workDate:string;checkIn?:string;checkOut?:string;breakMinutes:number;status:AttendanceStatus;notes?:string})=>call<{id:string}>('/attendance',{method:'POST',body:JSON.stringify(payload)}),
    update:(id:string,payload:{employeeId:string;workDate:string;checkIn?:string;checkOut?:string;breakMinutes:number;status:AttendanceStatus;notes?:string})=>call<void>(`/attendance/${id}`,{method:'PUT',body:JSON.stringify(payload)})
  },
  leave: {
    list:(filters:{employeeId?:string;status?:LeaveStatus}={})=>{
      const params=new URLSearchParams(Object.entries(filters).filter(([,v])=>Boolean(v)) as [string,string][]);
      return call<LeaveDto[]>(`/leave-requests${params.size?`?${params}`:''}`);
    },
    create:(payload:{employeeId:string;type:LeaveType;startDate:string;endDate:string;requestedDays:number;reason:string})=>call<{id:string;status:LeaveStatus}>('/leave-requests',{method:'POST',body:JSON.stringify(payload)}),
    review:(id:string,status:'Approved'|'Rejected',comment?:string)=>call<void>(`/leave-requests/${id}/review`,{method:'PATCH',body:JSON.stringify({status,comment})})
  }
};


export const leaveBalanceApi = {
  list: (year:number) => call<Array<{employeeId:string;employeeName:string;year:number;annualDays:number;carryOverDays:number;usedDays:number;remainingDays:number}>>(`/leave-balances?year=${year}`),
  set: (body:{employeeId:string;year:number;annualDays:number;carryOverDays:number}) => call('/leave-balances',{method:'PUT',body:JSON.stringify(body)})
};
