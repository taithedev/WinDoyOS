import {neon} from '@neondatabase/serverless';
import {randomBytes,scrypt,timingSafeEqual,createHash} from 'node:crypto';
import {promisify} from 'node:util';
const derive=promisify(scrypt);
const digest=x=>createHash('sha256').update(x).digest('hex');
const publicAccount=r=>({id:r.id,username:r.username,preferences:r.preferences});
const hash=async(p,s)=>Buffer.from(await derive(p,s,64)).toString('hex');
export default async function handler(req,res){
 res.setHeader('Cache-Control','no-store');
 if(req.method!=='POST')return res.status(405).json({error:'POST required'});
 try{
 const sql=neon(process.env.DATABASE_URL);
 const b=typeof req.body==='string'?JSON.parse(req.body):req.body||{};
 const action=b.action,username=typeof b.username==='string'?b.username.trim().toLowerCase():'',password=typeof b.password==='string'?b.password:'';
 if(action==='register'||action==='login'){
  if(!/^[a-z0-9_]{3,24}$/.test(username)||password.length<10||password.length>128)return res.status(400).json({error:'Use a 3–24 character username and 10–128 character password.'});
  const bucket=Math.floor(Date.now()/600000);
  const ip=String(req.headers['x-real-ip']||req.headers['x-forwarded-for']||'unknown').split(',')[0].trim();
  for(const [key,limit] of [[digest('ip:'+ip),30],[digest('account:'+username),10]]){
   const [r]=await sql`INSERT INTO auth_limits(key,bucket,hits) VALUES(${key},${bucket},1) ON CONFLICT(key,bucket) DO UPDATE SET hits=auth_limits.hits+1 RETURNING hits`;
   if(r.hits>limit)return res.status(429).json({error:'Too many attempts. Try again later.'});
  }
  let row;
  if(action==='register'){
   const salt=randomBytes(24).toString('hex'),pw=salt+':'+await hash(password,salt);
   [row]=await sql`INSERT INTO accounts(username,password_hash) VALUES(${username},${pw}) ON CONFLICT(username) DO NOTHING RETURNING id,username,preferences`;
   if(!row)return res.status(409).json({error:'Username unavailable'});
  }else{
   [row]=await sql`SELECT id,username,preferences,password_hash FROM accounts WHERE username=${username}`;
   const [salt,expected]=(row?.password_hash||'000000000000000000000000000000000000000000000000:'+ '0'.repeat(128)).split(':');
   const actual=await hash(password,salt);
   if(!row||!timingSafeEqual(Buffer.from(expected,'hex'),Buffer.from(actual,'hex')))return res.status(401).json({error:'Invalid credentials'});
  }
  const token=randomBytes(32).toString('hex'),tokenHash=digest(token);
  await sql`INSERT INTO sessions(token_hash,account_id) VALUES(${tokenHash},${row.id})`;
  return res.status(200).json({account:publicAccount(row),token});
 }
 const token=String(req.headers.authorization||'').replace(/^Bearer /,'');
 if(!/^[a-f0-9]{64}$/.test(token))return res.status(401).json({error:'Sign in first'});
 const th=digest(token);
 const [row]=await sql`SELECT a.id,a.username,a.preferences FROM sessions s JOIN accounts a ON a.id=s.account_id WHERE s.token_hash=${th} AND s.expires_at>now()`;
 if(!row)return res.status(401).json({error:'Session expired'});
 if(action==='logout'){await sql`DELETE FROM sessions WHERE token_hash=${th}`;return res.status(200).json({ok:true});}
 if(action==='me')return res.status(200).json({account:publicAccount(row)});
 if(action==='preferences'){
  if(typeof b.theme!=='string'||!/^theme-(00[1-9]|0[1-9][0-9]|100)$/.test(b.theme))return res.status(400).json({error:'Invalid theme'});
  const [updated]=await sql`UPDATE accounts SET preferences=jsonb_set(preferences,'{theme}',to_jsonb(${b.theme}::text),true) WHERE id=${row.id} RETURNING id,username,preferences`;
  return res.status(200).json({account:publicAccount(updated)});
 }
 return res.status(400).json({error:'Unknown action'});
 }catch(e){return res.status(500).json({error:'Account service unavailable'});}
}