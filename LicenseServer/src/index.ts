export interface Env { DB: D1Database; ADMIN_TOKEN: string; }
const reply = (data: unknown, status = 200) => new Response(JSON.stringify(data), {status, headers: {"content-type":"application/json","cache-control":"no-store"}});
const hash = async (s: string) => Array.from(new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(s)))).map(x=>x.toString(16).padStart(2,"0")).join("");
const isText = (v: unknown): v is string => typeof v === "string" && v.length > 0 && v.length <= 128;
const makeKey = () => { const a="ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; const b=crypto.getRandomValues(new Uint8Array(16)); return "ABV-"+[0,4,8,12].map(i=>Array.from(b.slice(i,i+4)).map(n=>a[n%a.length]).join("")).join("-"); };
const isAdmin = (r: Request,e: Env) => r.headers.get("authorization") === "Bearer "+e.ADMIN_TOKEN;
export default { async fetch(req: Request, env: Env): Promise<Response> {
 if(req.method!=="POST") return reply({error:"method_not_allowed"},405);
 const path=new URL(req.url).pathname; let b:any;
 try { b=await req.json(); } catch { return reply({error:"invalid_json"},400); }
 if(path==="/v1/admin/create" || path==="/v1/admin/revoke" || path==="/v1/admin/reset-device") {
  if(!isAdmin(req,env)) return reply({error:"unauthorized"},401);
  if(path.endsWith("/create")) {
   if(!isText(b.product)) return reply({error:"invalid_product"},400);
   const key=makeKey(), expires=b.expiresAt==null?null:Number(b.expiresAt);
   if(expires!==null && (!Number.isFinite(expires)||expires<=Date.now())) return reply({error:"invalid_expiry"},400);
   await env.DB.prepare("INSERT INTO licenses (key_hash,product,expires_at,created_at) VALUES (?,?,?,?)").bind(await hash(key),b.product,expires,Date.now()).run();
   return reply({key,product:b.product,expiresAt:expires},201);
  }
  if(!isText(b.key)) return reply({error:"invalid_key"},400);
  const h=await hash(b.key.trim().toUpperCase());
  const q=path.endsWith("/revoke")
   ? await env.DB.prepare("UPDATE licenses SET revoked=1 WHERE key_hash=?").bind(h).run()
   : await env.DB.prepare("UPDATE licenses SET device_id=NULL,activated_at=NULL WHERE key_hash=?").bind(h).run();
  return reply({ok:(q.meta.changes||0)>0});
 }
 if(path==="/v1/activate" || path==="/v1/validate") {
  if(!isText(b.key)||!isText(b.product)||!isText(b.deviceId)) return reply({valid:false,error:"invalid_request"},400);
  const h=await hash(b.key.trim().toUpperCase());
  const row=await env.DB.prepare("SELECT product,device_id,expires_at,revoked FROM licenses WHERE key_hash=?").bind(h).first<any>();
  if(!row||row.product!==b.product||row.revoked) return reply({valid:false,error:"invalid_license"},403);
  if(row.expires_at && row.expires_at<=Date.now()) return reply({valid:false,error:"expired"},403);
  if(path.endsWith("/activate")) {
   if(row.device_id && row.device_id!==b.deviceId) return reply({valid:false,error:"device_limit_reached"},403);
   await env.DB.prepare("UPDATE licenses SET device_id=COALESCE(device_id,?),activated_at=COALESCE(activated_at,?) WHERE key_hash=?").bind(b.deviceId,Date.now(),h).run();
  } else if(row.device_id!==b.deviceId) return reply({valid:false,error:"device_not_activated"},403);
  return reply({valid:true,product:b.product});
 }
 return reply({error:"not_found"},404);
}};
