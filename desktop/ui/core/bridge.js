let sequence=0;
const pending=new Map();
window.chrome?.webview?.addEventListener('message',({data:m})=>{const p=pending.get(m.id);if(!p)return;clearTimeout(p.timer);pending.delete(m.id);m.ok?p.resolve(m.value):p.reject(new Error(m.value));});
export function call(cmd,args={}){return new Promise((resolve,reject)=>{if(!window.chrome?.webview){reject(new Error('Open WinDoyOS in its Windows host.'));return;}const id=String(++sequence);const timer=setTimeout(()=>{pending.delete(id);reject(new Error('Request timed out'));},cmd==='pickExe'?300000:30000);pending.set(id,{resolve,reject,timer});window.chrome.webview.postMessage({id,cmd,...args});});}
export const $=(s,root=document)=>root.querySelector(s);
export function el(tag,cls,text){const n=document.createElement(tag);if(cls)n.className=cls;if(text!==undefined)n.textContent=text;return n;}
export function button(text,fn,cls='action'){const b=el('button',cls,text);b.onclick=fn;return b;}
export function input(placeholder,type='text'){const n=el('input','field');n.placeholder=placeholder;n.type=type;return n;}
