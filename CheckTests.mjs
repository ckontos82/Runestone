import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
const source=readFileSync(new URL('./FairCheck.html',import.meta.url),'utf8');
const elements={};
const doc={getElementById:id=>elements[id]??={value:'',textContent:''}};
const signature='95a9f9f5b231b7714de1553105d8ffdf3dcda24cfdb1e689319bccf79a9c8ce430a91b811fbfaf763900bc998b5d686a';
let mode='ok';
const fake=async url=>{
  assert.ok(url.endsWith('/public/42'));
  if(mode==='missing'&&!url.startsWith('https://api.drand.sh/'))throw Error();
  return {ok:true,json:async()=>({round:mode==='bad'?41:42,signature,randomness:rand})};
};
const ctx=vm.createContext({document:doc,crypto,TextEncoder,AbortSignal,fetch:fake,setTimeout});
for(const [,script] of source.matchAll(/<script[^>]*>([\s\S]*?)<\/script>/g))vm.runInContext(script,ctx);
const id='1143925473542144000', rand='8ada64bae5c6c0f5540a6a13af56e663240edfbd2c76ac6a8f27671eb7259ce3';
for(const [cmd,total] of [['fair d20 + 5 + d4 ADV',18],['fair d20+5 dis',17],['fair 4D6kh3',13],['fair 100d1000',47743]]){
  const q=ctx.parse('https://discord.com/channels/1/2/'+id,cmd);
  assert.equal(q.round,42);
  const r=await ctx.recalculate(q,rand);
  assert.equal(r.total,total);
  assert.equal(ctx.compare(r.receipt,r),'match');
  assert.equal(ctx.compare(r.receipt+'1',r),'mismatch');
}
for(const text of ['fair d20+5 adv dis','fair 1 2d6','fair d8 adv','fair d20|secret','fair d20+5 #1','fair d20+d20 dis','fair 101d6'])
  assert.throws(()=>ctx.parse(id,text));
elements.demo.onclick();
await new Promise(r=>setTimeout(r,100));
assert.equal(elements.total.textContent,18);
await ctx.run(false);
assert.match(elements.status.textContent,/συμφωνεί/);
elements.receipt.value=elements.receipt.value.replace('11,5,2','11,1,2');
await ctx.run(false);
assert.equal(elements.result.className,'bad');
elements.receipt.value='';
await ctx.run(false);
assert.equal(elements.total.textContent,18);
for(mode of ['missing','bad']) {
  await ctx.run(false);
  assert.equal(elements.result.className,'bad');
  assert.equal(elements.total.textContent,'');
}
console.log('PASS: independent fixtures, demo, input validation, altered receipt, missing bot, relay failures.');
