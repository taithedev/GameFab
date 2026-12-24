import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';

test('new title clears old counts immediately and obsolete errors stay silent', async () => {
  const elements = new Map();
  const get = id => {
    if (!elements.has(id)) elements.set(id,{value:'',textContent:'',addEventListener() {}});
    return elements.get(id);
  };
  const pending = new Map();
  runInNewContext(readFileSync(new URL('../public/app.js',import.meta.url),'utf8'), {
    document:{getElementById:get}, location:{search:'',pathname:'/'},history:{replaceState(){}},
    URLSearchParams, fetch: url=>new Promise((ok,fail)=>pending.set(url,{ok,fail})),
  });
  const start = id => {get('title').value=id; return get('title').onchange();};
  const success = (id,total) => pending.get('/api/titles/'+id+'/overview').ok({ok:true,json:async()=>({counts:{total,active_24h:0},catalog:[]})});
  const first=start('first');success('first',42);await first;
  assert.equal(get('players').textContent,42);
  const stale=start('stale');
  assert.equal(get('players').textContent,'—');
  assert.match(get('overview').textContent,/Loading/);
  const latest=start('latest');success('latest',9);await latest;
  pending.get('/api/titles/stale/overview').fail(Error('offline'));await stale;
  assert.deepEqual([get('players').textContent,get('status').textContent],[9,'']);
  const broken=start('broken');pending.get('/api/titles/broken/overview').fail(Error('connection lost'));await broken;
  assert.match(get('overview').textContent,/Refresh/);
  assert.equal(get('players').textContent,'—');
});

test('malformed successful response retains retry state and does not display partial metrics', async () => {
  const elements=new Map();
  const get=id=>{
    if(!elements.has(id))elements.set(id,{value:'',textContent:'',addEventListener(){}});
    return elements.get(id);
  };
  let reply;
  runInNewContext(readFileSync(new URL('../public/app.js',import.meta.url),'utf8'),{
    document:{getElementById:get}, location:{search:'',pathname:'/'},history:{replaceState(){}},
    URLSearchParams,fetch:()=>Promise.resolve({ok:true,json:async()=>reply})
  });
  get('title').value='title';
  for(const malformed of [{},{counts:{total:3,active_24h:1},catalog:null},{counts:{total:-1,active_24h:0},catalog:[]}]){
    reply=malformed;await get('title').onchange();
    assert.match(get('overview').textContent,/Refresh/);
    assert.equal(get('players').textContent,'—');
    assert.equal(get('active').textContent,'—');
    assert.equal(get('items').textContent,'—');
  }
  reply={counts:{total:3,active_24h:1},catalog:[{}]};await get('title').onchange();
  assert.deepEqual(['players','active','items'].map(id=>get(id).textContent),[3,1,1]);
});