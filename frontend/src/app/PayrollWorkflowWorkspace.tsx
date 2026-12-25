import { useEffect, useState } from 'react';
import { CheckCircle2, Circle, GitBranch, XCircle } from 'lucide-react';
import { payrollApi } from '../services/payrollApi';
import { payrollWorkflowApi, type ApprovalStep } from '../services/payrollWorkflowApi';

type Run = { id:string; year:number; month:number; currency:string; status:string; totalNetPay:number };
export default function PayrollWorkflowWorkspace({isFa}:{isFa:boolean}) {
 const [runs,setRuns]=useState<Run[]>([]); const [selected,setSelected]=useState(''); const [steps,setSteps]=useState<ApprovalStep[]>([]); const [comment,setComment]=useState(''); const [busy,setBusy]=useState(false); const [error,setError]=useState(''); const [notice,setNotice]=useState('');
 const msg=(fa:string,en:string)=>isFa?fa:en;
 const load=async()=>{setError('');try{const data=await payrollApi.runs() as Run[];setRuns(data);if(selected){try{setSteps(await payrollWorkflowApi.get(selected));}catch{setSteps([]);}}}catch(e){setError(e instanceof Error?e.message:'Unable to load payroll runs.');}};
 useEffect(()=>{void load();},[]);
 useEffect(()=>{if(!selected){setSteps([]);return;}void payrollWorkflowApi.get(selected).then(setSteps).catch(()=>setSteps([]));},[selected]);
 const run= runs.find(x=>x.id===selected);
 const start=async()=>{setBusy(true);setError('');try{setSteps(await payrollWorkflowApi.start(selected));setNotice(msg('گردش تأیید ایجاد شد.','Approval workflow started.'));await load();}catch(e){setError(e instanceof Error?e.message:'Request failed');}finally{setBusy(false);}};
 const action=async(approve:boolean,id:string)=>{setBusy(true);setError('');try{const result=approve?await payrollWorkflowApi.approve(id,comment):await payrollWorkflowApi.reject(id,comment);setSteps(result);setComment('');setNotice(approve?msg('مرحله تأیید شد.','Step approved.'):msg('درخواست رد شد.','Approval rejected.'));await load();}catch(e){setError(e instanceof Error?e.message:'Request failed');}finally{setBusy(false);}};
 return <div className="payroll-workspace"><section className="welcome-row"><div><div className="eyebrow">{msg('کنترل و حاکمیت سازمانی','GOVERNANCE & CONTROL')}</div><h1>{msg('گردش تأیید حقوق','Payroll approval workflow')}</h1><p>{msg('تأیید مرحله‌ای حقوق با ثبت کاربر، زمان و توضیحات هر تصمیم.','Sequential payroll approvals with actor, timestamp and decision comments.')}</p></div><GitBranch size={30}/></section>
 {error&&<div className="workspace-alert error">{error}</div>}{notice&&<div className="workspace-alert success">{notice}</div>}
 <section className="panel payroll-controls"><label>{msg('دوره حقوق','Payroll run')}<select value={selected} onChange={e=>setSelected(e.target.value)}><option value="">{msg('انتخاب دوره','Select a payroll run')}</option>{runs.map(r=><option key={r.id} value={r.id}>{r.year}/{String(r.month).padStart(2,'0')} · {r.status} · {r.currency}</option>)}</select></label>{run&&<div><b>{msg('خالص پرداختی','Net pay')}: </b>{run.totalNetPay.toLocaleString()} {run.currency}</div>}</section>
 {run&&<section className="panel"><div className="panel-heading"><div><h2>{msg('مراحل تأیید','Approval steps')}</h2><p>{msg('مرحله بعدی فقط پس از تکمیل مرحله قبلی فعال می‌شود.','Each step becomes actionable only after the previous step is completed.')}</p></div>{steps.length===0&&<button className="btn-primary" disabled={busy||run.status!=='PendingApproval'} onClick={()=>void start()}>{msg('شروع گردش تأیید','Start approval')}</button>}</div>
 {steps.length===0?<p className="empty-state">{msg('برای این دوره هنوز گردش تأیید ایجاد نشده است. دوره باید ابتدا برای تأیید ارسال شده باشد.','No workflow exists yet. The payroll run must first be submitted for approval.')}</p>:<><div className="rule-grid">{steps.map(step=><div className="rule-row" key={step.id}><div>{step.status==='Approved'?<CheckCircle2 color="green"/>:step.status==='Rejected'?<XCircle color="crimson"/>:<Circle/>}</div><div><b>{step.sequence}. {step.requiredRole}</b><small>{step.status}{step.actionedAtUtc?` · ${new Date(step.actionedAtUtc).toLocaleString()}`:''}</small>{step.comment&&<small>{step.comment}</small>}</div></div>)}</div>
 {steps.some(s=>s.status==='Pending')&&<div className="rule-form"><label>{msg('توضیحات تصمیم (اختیاری)','Decision comment (optional)')}<textarea value={comment} maxLength={1000} onChange={e=>setComment(e.target.value)} /></label><div className="modal-actions">{(()=>{const current=steps.find(s=>s.status==='Pending');return current?<><button className="btn-secondary" disabled={busy} onClick={()=>void action(false,current.id)}>{msg('رد درخواست','Reject')}</button><button className="btn-primary" disabled={busy} onClick={()=>void action(true,current.id)}>{msg('تأیید مرحله','Approve step')}</button></>:null;})()}</div></div>}</>}
 </section>}
 </div>;
}
