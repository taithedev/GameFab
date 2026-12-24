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
function options(id,rows,preferred){const s=$(id),old=preferred??s.value;s.replaceChildren(new Option('Select…',''));for(const r of rows)s.add(new Option(r.name+' · '+r.id.slice(0,8),r.id));if(rows.some(x=>x.id===old))s.value=old;}
async function studios(preferred){options('studio',await api('/studios'),preferred);await titles();}
async function titles(preferred){
 const request=++titleRequest, studio=val('studio'), previous=preferred??val('title');
 options('title',[]);await overview();
 let rows;
 try { rows=studio?await api('/studios/'+studio+'/titles'):[]; }
 catch(error){if(request===titleRequest&&studio===val('studio'))throw error;return;}
 if(request!==titleRequest||studio!==val('studio'))return;
 options('title',rows,previous);
 await overview();
}
function selected(){if(!val('title'))throw Error('Select a title');return '/titles/'+val('title');}
async function overview(){
 const request=++overviewRequest,title=val('title');
 const current=()=>request===overviewRequest&&title===val('title');
 $('setupHint').textContent=!val('studio')?'Create or select a studio to get started.':!title?'Create a title in this studio to get your integration ID.':'Your title is ready. Copy its ID to configure the Unity SDK.';
 $('copyTitle').hidden=!title;
 for(const id of ['players','active','items'])$(id).textContent='—';
 $('overview').textContent=title?'Loading title overview…':'Select a title.';
 if(!title)return;
 let d;
 try {
  d=await api('/titles/'+title+'/overview');
  if(!Number.isSafeInteger(d.counts?.total)||d.counts.total<0||!Number.isSafeInteger(d.counts?.active_24h)||d.counts.active_24h<0||d.counts.active_24h>d.counts.total||!Array.isArray(d.catalog))throw Error('Unexpected title overview. Refresh to try again.');
 }
 catch(error){
  if(!current())return;
  $('overview').textContent='Could not load this title overview. Refresh to try again.';
  throw error;
 }
 if(!current())return;
 $('players').textContent=d.counts.total;
 $('active').textContent=d.counts.active_24h;
 $('items').textContent=d.catalog.length;
 $('overview').textContent='Title ID: '+title+'\n'+JSON.stringify(d,null,2);
}
function creds(){return {email:val('email'),password:val('password')};}
bind('register',async()=>{const d=await api('/auth/register',creds());$('password').value='';status(d.message+' · Developer ID: '+d.developerId);});
bind('resend',async()=>{await api('/auth/resend',creds());status('Verification requested.');});
bind('verify',async()=>{await api('/auth/verify',{token:verify});$('verify').hidden=true;status('Verified. Sign in.');});
bind('login',async()=>{const d=await api('/auth/login',creds());session=d.token;$('password').value='';$('identity').textContent='Developer ID: '+d.developerId;$('auth').hidden=true;$('workspacePicker').hidden=false;$('workspace').hidden=false;$('logout').hidden=false;$('heading').textContent='Developer dashboard';status('Signed in');await studios();},'authForm');
bind('logout',async()=>{await api('/auth/logout',{});location.reload();});
bind('refresh',()=>studios());
bind('copyTitle',async()=>{const title=val('title');if(!title)return;await navigator.clipboard.writeText(title);status('Title ID copied.');});
$('studio').onchange=()=>titles().catch(e=>status(e.message));
$('title').onchange=()=>overview().catch(e=>status(e.message));
bind('newStudio',async()=>{const name=val('name').trim();if(!name)throw Error('Enter a studio name');const created=await api('/studios',{name});$('name').value='';await studios(created.id);$('name').focus();status('Studio created. Name your first title next.');});
bind('newTitle',async()=>{const studio=val('studio'),name=val('name').trim();if(!studio)throw Error('Select a studio');if(!name)throw Error('Enter a title name');const created=await api('/studios/'+studio+'/titles',{name});$('name').value='';if(studio===val('studio'))await titles(created.id);status('Title created.');});
bind('invite',async()=>{if(!val('studio'))throw Error('Select a studio');if(val('scope')==='title')selected();await api('/studios/'+val('studio')+'/invite',{developerId:val('developerId'),role:val('role'),titleId:val('scope')==='title'?val('title'):null});status('Invitation emailed');});
bind('accept',async()=>{await api('/invitations/accept',{token:invite});$('accept').hidden=true;await studios();status('Invitation accepted');});
bind('saveCurrency',async()=>{await api(selected()+'/currency',{code:val('currency'),name:val('currencyName'),initialBalance:Number(val('balance'))});await overview();status('Currency saved');});
bind('saveItem',async()=>{await api(selected()+'/catalog',{itemId:val('itemId'),name:val('itemName'),currency:val('currency'),price:Number(val('price')),metadata:JSON.parse(val('metadata'))});await overview();status('Cosmetic saved');});
bind('saveScript',async()=>{await api(selected()+'/script',{name:val('scriptName'),definition:JSON.parse(val('definition'))});await overview();status('Function published');});