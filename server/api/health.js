import {neon} from '@neondatabase/serverless';
export default async function handler(req,res){
 res.setHeader('Cache-Control','no-store');
 if(req.method!=='GET')return res.status(405).json({error:'GET required'});
 try{
  const sql=neon(process.env.DATABASE_URL);
  const [row]=await sql`SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_name='accounts') AND EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_name='sessions') AS ready`;
  return res.status(row.ready?200:503).json({service:'Flow ID',database:row.ready?'ready':'unavailable'});
 }catch{return res.status(503).json({service:'Flow ID',database:'unavailable'});}
}