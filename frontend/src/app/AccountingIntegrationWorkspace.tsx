import { useEffect, useState } from 'react';
import { RefreshCw, Save, Send, FileDown, AlertCircle } from 'lucide-react';
import { accountingIntegrationApi, type AccountMapping, type IntegrationBatch } from '../services/accountingIntegrationApi';

const defaults:AccountMapping[] = [
 ['SALARY_EXPENSE','Salary expense','6100','Salary expense','Debit'],
 ['EMPLOYER_INSURANCE_EXPENSE','Employer insurance expense','6110','Employer insurance expense','Debit'],
 ['NET_PAYABLE','Net salary payable','2100','Net salary payable','Credit'],
 ['INCOME_TAX_PAYABLE','Income tax payable','2110','Income tax payable','Credit'],
 ['EMPLOYEE_INSURANCE_PAYABLE','Employee insurance payable','2120','Employee insurance payable','Credit'],
 ['OTHER_DEDUCTIONS_PAYABLE','Other deductions payable','2130','Other deductions payable','Credit'],
 ['EMPLOYER_INSURANCE_PAYABLE','Employer insurance payable','2140','Employer insurance payable','Credit']
].map(([sourceCode,sourceName,targetAccountCode,targetAccountName,entrySide])=>({sourceCode,sourceName,targetAccountCode,targetAccountName,entrySide:entrySide as 'Debit'|'Credit',isActive:true}));

export default function AccountingIntegrationWorkspace({isFa}:{isFa:boolean}){
 const [mappings,setMappings]=useState<AccountMapping[]>(defaults); const [batches,setBatches]=useState<IntegrationBatch[]>([]);
 const [year,setYear]=useState(new Date().getFullYear()); const [month,setMonth]=useState(new Date().getMonth()+1);
 const [loading,setLoading]=useState(false); const [error,setError]=useState(''); const [notice,setNotice]=useState('');
 const msg=(fa:string,en:string)=>isFa?fa:en;
 async function load(){setLoading(true);setError('');try{const [m,b]=await Promise.all([accountingIntegrationApi.mappings(),accountingIntegrationApi.batches()]);if(m.length)setMappings(m);setBatches(b);}catch(e){setError(e instanceof Error?e.message:'Unable to load integration data');}finally{setLoading(false);}}
 useEffect(()=>{void load();},[]);
 function update(index:number,patch:Partial<AccountMapping>){setMappings(old=>old.map((m,i)=>i===index?{...m,...patch}:m));}
 async function save(){setLoading(true);setError('');setNotice('');try{setMappings(await accountingIntegrationApi.saveMappings(mappings));setNotice(msg('نگاشت حساب‌ها ذخیره شد.','Account mappings saved.'));}catch(e){setError(e instanceof Error?e.message:'Save failed');}finally{setLoading(false);}}
 async function prepare(){setLoading(true);setError('');setNotice('');try{const batch=await accountingIntegrationApi.prepare(year,month);setNotice(msg(`بسته حسابداری آماده شد؛ ${batch.entryCount} ردیف.`,`Accounting batch prepared; ${batch.entryCount} entries.`));await load();}catch(e){setError(e instanceof Error?e.message:'Batch preparation failed');}finally{setLoading(false);}}
 const status=(s:number)=>s===0?msg('آماده','Prepared'):s===1?msg('خروجی گرفته‌شده','Exported'):s===2?msg('پذیرفته‌شده','Accepted'):msg('ردشده','Rejected');
 return <section className="reports-workspace"><div className="analytics-toolbar"><div><h2>{msg('یکپارچه‌سازی حسابداری','Accounting integration')}</h2><p>{msg('نگاشت کدینگ حساب‌ها و آماده‌سازی بسته قابل انتقال به ERP','Map ledger accounts and prepare an ERP-importable batch')}</p></div><button className="btn-secondary" onClick={load} disabled={loading}><RefreshCw size={15}/>{msg('بروزرسانی','Refresh')}</button></div>
 {error&&<div className="workspace-alert error"><AlertCircle size={16}/>{error}</div>}{notice&&<div className="workspace-alert">{notice}</div>}
 <div className="panel report-panel"><div className="panel-heading"><div><h2>{msg('نگاشت کدینگ حساب‌ها','Chart of accounts mapping')}</h2><p>{msg('کدهای مقصد را با کدینگ تأییدشده سازمان جایگزین کنید.','Replace target codes with your approved chart of accounts.')}</p></div><button className="btn-primary" onClick={save} disabled={loading}><Save size={15}/>{msg('ذخیره نگاشت‌ها','Save mappings')}</button></div>
 <div className="table-wrap"><table><thead><tr>{[msg('کد منبع','Source'),msg('نام منبع','Source name'),msg('کد حساب مقصد','Target account'),msg('نام حساب مقصد','Target name'),msg('ماهیت','Side'),msg('فعال','Active')].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{mappings.map((m,i)=><tr key={m.sourceCode}><td><code>{m.sourceCode}</code></td><td>{m.sourceName}</td><td><input aria-label={`Target account ${m.sourceCode}`} value={m.targetAccountCode} onChange={e=>update(i,{targetAccountCode:e.target.value})}/></td><td><input aria-label={`Target name ${m.sourceCode}`} value={m.targetAccountName} onChange={e=>update(i,{targetAccountName:e.target.value})}/></td><td><select value={m.entrySide} onChange={e=>update(i,{entrySide:e.target.value as 'Debit'|'Credit'})}><option value="Debit">{msg('بدهکار','Debit')}</option><option value="Credit">{msg('بستانکار','Credit')}</option></select></td><td><input type="checkbox" checked={m.isActive} onChange={e=>update(i,{isActive:e.target.checked})}/></td></tr>)}</tbody></table></div></div>
 <div className="panel report-panel"><div className="panel-heading"><div><h2>{msg('آماده‌سازی بسته حسابداری','Prepare accounting batch')}</h2><p>{msg('برای دوره تأییدشده، پرداخت‌شده یا بسته‌شده بسته‌ای با کلید جلوگیری از ارسال تکراری ساخته می‌شود.','Create an idempotent transfer package for an approved, paid or closed payroll period.')}</p></div><div className="analytics-filters"><input type="number" value={year} onChange={e=>setYear(Number(e.target.value))} min="2000" max="2200"/><select value={month} onChange={e=>setMonth(Number(e.target.value))}>{Array.from({length:12},(_,i)=>i+1).map(m=><option key={m} value={m}>{m}</option>)}</select><button className="btn-primary" onClick={prepare} disabled={loading}><Send size={15}/>{msg('آماده‌سازی','Prepare')}</button></div></div>
 <div className="table-wrap"><table><thead><tr>{[msg('دوره','Period'),msg('ارز','Currency'),msg('وضعیت','Status'),msg('شناسه یکتا','Idempotency key'),msg('تاریخ ایجاد','Created')].map(x=><th key={x}>{x}</th>)}</tr></thead><tbody>{batches.map(b=><tr key={b.id}><td>{b.year}-{String(b.month).padStart(2,'0')}</td><td>{b.currency}</td><td>{status(b.status)}</td><td><code>{b.idempotencyKey}</code></td><td>{new Date(b.createdAtUtc).toLocaleString(isFa?'fa-IR':'en-GB')}</td></tr>)}{!batches.length&&<tr><td colSpan={5}>{msg('هنوز بسته‌ای ایجاد نشده است.','No batches have been prepared yet.')}</td></tr>}</tbody></table></div>
 <p className="empty-state">{msg('این مرحله بسته استاندارد و سابقه همگام‌سازی را آماده می‌کند؛ ارسال مستقیم به ERP تا زمان مشخص‌شدن محصول مقصد و API آن فعال نیست.','This phase prepares a standard package and sync history. Direct ERP delivery remains disabled until the target product and its API contract are configured.')}</p></div>
 </section>;
}
