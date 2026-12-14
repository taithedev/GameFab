const $=id=>document.getElementById(id),val=id=>$(id).value;
let session='', titleRequest=0, overviewRequest=0;
const params=new URLSearchParams(location.search);
const verify=params.get('verify'),invite=params.get('invite');
history.replaceState(null,'',location.pathname);
$('verify').hidden=!verify;
$('accept').hidden=!invite;
function status(s){$('status').textContent=s;}
async function api(path,body){const headers={'Content-Type':'application/json'};if(session)headers.Authorization='Bearer '+session;const r=await fetch('/api'+path,{method:body===undefined?'GET':'POST',headers,body:body===undefined?undefined:JSON.stringify(body)});const data=await r.json().catch(()=>null);if(!r.ok)throw Error(data?.error||'Request failed (HTTP '+r.status+'). Try again.');if(!data)throw Error('Unexpected server response. Try again.');return data;}
function bind(id,fn,form){(form?$(form):$(id)).addEventListener(form?'submit':'click',async e=>{if(form)e.preventDefault();const b=$(id);b.disabled=true;try{await fn();}catch(e){status(e.message);}finally{b.disabled=false;}});}
function options(id,rows){const s=$(id),old=s.value;s.replaceChildren(new Option('Select…',''));for(const r of rows)s.add(new Option(r.name+' · '+r.id.slice(0,8),r.id));if(rows.some(x=>x.id===old))s.value=old;}
async function studios(){options('studio',await api('/studios'));await titles();}
async function titles(){
 const request=++titleRequest, studio=val('studio'), previous=val('title');
 options('title',[]);await overview();
 const rows=studio?await api('/studios/'+studio+'/titles'):[];
 if(request!==titleRequest||studio!==val('studio'))return;
 options('title',rows);
 if(rows.some(x=>x.id===previous))$('title').value=previous;
 await overview();
}
function selected(){if(!val('title'))throw Error('Select a title');return '/titles/'+val('title');}
async function overview(){const request=++overviewRequest,title=val('title');if(!title){for(const id of ['players','active','items'])$(id).textContent='—';$('overview').textContent='Select a title.';return;}const d=await api(selected()+'/overview');if(request!==overviewRequest||title!==val('title'))return;$('players').textContent=d.counts.total;$('active').textContent=d.counts.active_24h;$('items').textContent=d.catalog.length;$('overview').textContent='Title ID: '+val('title')+'\n'+JSON.stringify(d,null,2);}
function creds(){return {email:val('email'),password:val('password')};}
bind('register',async()=>{const d=await api('/auth/register',creds());$('password').value='';status(d.message+' · Developer ID: '+d.developerId);});
bind('resend',async()=>{await api('/auth/resend',creds());status('Verification requested.');});
bind('verify',async()=>{await api('/auth/verify',{token:verify});$('verify').hidden=true;status('Verified. Sign in.');});
bind('login',async()=>{const d=await api('/auth/login',creds());session=d.token;$('password').value='';$('identity').textContent='Developer ID: '+d.developerId;$('auth').hidden=true;$('workspacePicker').hidden=false;$('workspace').hidden=false;$('logout').hidden=false;$('heading').textContent='Developer dashboard';status('Signed in');await studios();},'authForm');
bind('logout',async()=>{await api('/auth/logout',{});location.reload();});
bind('refresh',studios);
$('studio').onchange=()=>titles().catch(e=>status(e.message));
$('title').onchange=()=>overview().catch(e=>status(e.message));
bind('newStudio',async()=>{await api('/studios',{name:val('name')});await studios();status('Studio created');});
bind('newTitle',async()=>{if(!val('studio'))throw Error('Select a studio');await api('/studios/'+val('studio')+'/titles',{name:val('name')});await titles();status('Title created');});
bind('invite',async()=>{if(!val('studio'))throw Error('Select a studio');if(val('scope')==='title')selected();await api('/studios/'+val('studio')+'/invite',{developerId:val('developerId'),role:val('role'),titleId:val('scope')==='title'?val('title'):null});status('Invitation emailed');});
bind('accept',async()=>{await api('/invitations/accept',{token:invite});$('accept').hidden=true;await studios();status('Invitation accepted');});
bind('saveCurrency',async()=>{await api(selected()+'/currency',{code:val('currency'),name:val('currencyName'),initialBalance:Number(val('balance'))});await overview();status('Currency saved');});
bind('saveItem',async()=>{await api(selected()+'/catalog',{itemId:val('itemId'),name:val('itemName'),currency:val('currency'),price:Number(val('price')),metadata:JSON.parse(val('metadata'))});await overview();status('Cosmetic saved');});
bind('saveScript',async()=>{await api(selected()+'/script',{name:val('scriptName'),definition:JSON.parse(val('definition'))});await overview();status('Function published');});