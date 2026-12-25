import { useEffect, useState } from 'react';
import { Bell, CheckCheck, RefreshCw, FileText } from 'lucide-react';
import { notificationsApi, type NotificationDto } from '../services/notificationsApi';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';

export default function NotificationsWorkspace({isFa}:{isFa:boolean}){
 const [rows,setRows]=useState<NotificationDto[]>([]);const [loading,setLoading]=useState(false);const [error,setError]=useState('');
 const msg=(fa:string,en:string)=>isFa?fa:en;
 async function load(){setLoading(true);setError('');try{setRows(await notificationsApi.list());}catch(e){setError(e instanceof Error?e.message:'Unable to load notifications');}finally{setLoading(false);}}
 async function mark(id:string){try{await notificationsApi.markRead(id);setRows(old=>old.map(x=>x.id===id?{...x,readAtUtc:new Date().toISOString()}:x));}catch(e){setError(e instanceof Error?e.message:'Unable to update notification');}}
 async function all(){try{await notificationsApi.markAllRead();setRows(old=>old.map(x=>({...x,readAtUtc:x.readAtUtc??new Date().toISOString()})));}catch(e){setError(e instanceof Error?e.message:'Unable to update notifications');}}
 useEffect(()=>{void load();
  let connection: import('@microsoft/signalr').HubConnection | undefined; let active=true;
  try { const base=import.meta.env.VITE_API_BASE_URL??'https://localhost:7001/api/v1'; const session=JSON.parse(localStorage.getItem('ashkan.session')??'null');
   if(session?.accessToken){ connection=new HubConnectionBuilder().withUrl(`${base.replace(/\/api\/v1\/?$/,'')}/hubs/notifications`,{accessTokenFactory:()=>session.accessToken}).withAutomaticReconnect().configureLogging(LogLevel.Warning).build();
    connection.on('notification.updated',()=>{if(active)void load();}); connection.on('notifications.readAll',()=>{if(active)void load();}); void connection.start().catch(()=>{/* API remains usable through manual refresh when realtime is unavailable. */}); }
  } catch { /* Missing or invalid local session: REST remains available. */ }
  return ()=>{active=false;if(connection)void connection.stop();};
 },[]);
 return <section className="panel notifications-workspace"><div className="panel-heading"><div><h2><Bell size={20}/> {msg('اعلان‌های من','My notifications')}</h2><p>{msg('اعلان‌های شخصی مربوط به فیش حقوقی و رویدادهای منابع انسانی','Personal payslip and HR event notifications')}</p></div><div className="payslip-toolbar-actions"><button className="btn-secondary" onClick={()=>void all()} disabled={!rows.some(x=>!x.readAtUtc)}><CheckCheck size={15}/>{msg('خواندن همه','Mark all read')}</button><button className="btn-secondary" onClick={()=>void load()}><RefreshCw size={15}/>{msg('بروزرسانی','Refresh')}</button></div></div>{error&&<div className="error-panel">{error}</div>}{loading?<p>{msg('در حال بارگذاری…','Loading…')}</p>:<div className="notification-list">{rows.map(x=><article className={`notification-row ${x.readAtUtc?'read':''}`} key={x.id}><div className="notification-icon"><FileText size={18}/></div><div className="notification-copy"><b>{x.title}</b><p>{x.message}</p><small>{new Intl.DateTimeFormat(isFa?'fa-IR-u-ca-persian':'en-GB',{dateStyle:'medium',timeStyle:'short'}).format(new Date(x.createdAtUtc))}</small></div>{!x.readAtUtc&&<button className="text-link" onClick={()=>void mark(x.id)}>{msg('خواندم','Mark read')}</button>}</article>)}{!rows.length&&<p className="empty-state">{msg('اعلانی برای نمایش وجود ندارد.','You have no notifications yet.')}</p>}</div>}</section>
}
