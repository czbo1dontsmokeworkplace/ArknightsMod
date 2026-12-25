// Run from the mod root with NODE_PATH set to the same modules as AdvancedCast.
// node Tools/DuoBallista.cjs <extracted 5-10 root>
const fs=require("fs"),path=require("path"),{createCanvas,loadImage}=require("@napi-rs/canvas");
const raw=process.argv[2], dir=path.join(raw,"F/battle/prefabs/skins/trap.ab");
const dst="Content/NPCs/Enemy/FaustAndMephisto/Assets";
const read=p=>fs.readFileSync(p,"utf8");
// Keep Unity path IDs exact (including those outside Number's safe range).
const data=JSON.parse(read(path.join(raw,"参数/弩炮台/skin_ballis_default.json")), (_,v,ctx)=>typeof v==="number" && Math.abs(v)>Number.MAX_SAFE_INTEGER ? ctx.source : v).components;
const nodes=new Map(),parts=new Map();
for(const [id,type,,o] of data){
 if(type==="Transform") nodes.set(id,o);
 if(o.m_Mesh) parts.set(o.m_Mesh.m_PathID,o.m_GameObject.m_PathID);
}
const sub=(a,b)=>a.map((x,i)=>x-b[i]),dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0);
const cross=([x,y,z],[a,b,c])=>[y*c-z*b,z*a-x*c,x*b-y*a];
function transform(p,t){
 const q=Object.values(t.m_LocalRotation),offset=Object.values(t.m_LocalPosition);
 const a=cross(q,p),b=cross(q,a);
 return p.map((v,i)=>v+2*(q[3]*a[i]+b[i])+offset[i]);
}
// The OBJ exporter mirrors Unity's X. Stop at the local floor of the trap.
function parse(file){
 const id=path.parse(file).name.split("__")[1],vertices=[],uv=[],faces=[];
 let node=[...nodes.values()].find(n=>n.m_GameObject.m_PathID===parts.get(id)),chain=[];
 while(node.m_Father.m_PathID!==0){
  if(!nodes.get(node.m_Father.m_PathID).m_Father.m_PathID)break;
  chain.push(node);node=nodes.get(node.m_Father.m_PathID);
 }
 for(const line of read(path.join(dir,file)).split(/\r?\n/)){
  const [k,...a]=line.trim().split(/\s+/);
  if(k==="v"){
   let [x,y,z]=a.map(Number);
   [x,y,z]=chain.reduce(transform,[-x,y,z]);vertices.push([-x,y,z]);
  }
  if(k==="vt")uv.push(a.map(Number));
  if(k==="f")faces.push(a.map(s=>s.split("/").map(x=>Number(x)-1)));
 }
 return {vertices,uv,faces};
}
async function render(){
 const files=fs.readdirSync(dir),art=await loadImage(path.join(dir,files.find(s=>s.startsWith("TX_trap_007"))));
 const c=createCanvas(art.width,art.height),g=c.getContext("2d");g.drawImage(art,0,0);
 const tex=g.getImageData(0,0,c.width,c.height).data;
 const yaw=.53,pitch=.27,X=[Math.cos(yaw),0,-Math.sin(yaw)],Z=[Math.sin(yaw),0,Math.cos(yaw)];
 const Y=[-Z[0]*Math.sin(pitch),Math.cos(pitch),-Z[2]*Math.sin(pitch)],D=cross(X,Y);
 for(const base of [false,true]){
  const w=768,h=640,canvas=createCanvas(w,h),ctx=canvas.getContext("2d"),buf=ctx.createImageData(w,h);
  const depth=new Float32Array(w*h).fill(-Infinity);
  for(const file of files.filter(f=>f.endsWith(".obj")&&f.includes("pedestal")===base)){
   const {vertices,uv,faces}=parse(file);
   const screen=vertices.map(p=>[384+dot(p,X)*560,560-dot(p,Y)*560,dot(p,D)]);
   for(const face of faces){
    const [a,b,c]=face.map(([i])=>screen[i]),[s,t,u]=face.map(([,i])=>uv[i]);
    const [v,l,m]=face.map(([i])=>vertices[i]),n=cross(sub(l,v),sub(m,v));
    const light=.81+.48*Math.abs(dot(n,[.34,.89,.3]))/Math.max(1e-8,Math.hypot(...n));
    const [dx,dy]=sub(b,a),[ex,ey]=sub(c,a),det=dx*ey-dy*ex;
    if(Math.abs(det)<.00001)continue;
    for(let y=Math.max(0,Math.floor(Math.min(a[1],b[1],c[1])));y<=Math.min(h-1,Math.max(a[1],b[1],c[1]));y++)
    for(let x=Math.max(0,Math.floor(Math.min(a[0],b[0],c[0])));x<=Math.min(w-1,Math.max(a[0],b[0],c[0]));x++){
     const i=((x-a[0])*ey-(y-a[1])*ex)/det,j=(dx*(y-a[1])-dy*(x-a[0]))/det,k=1-i-j;
     if(Math.min(i,j,k)<-1e-6)continue;
     const z=a[2]*k+b[2]*i+c[2]*j,o=y*w+x;
     if(z<depth[o])continue;
     const sample=d=>s[d]*k+t[d]*i+u[d]*j;
     const at=4*(Math.floor((1-sample(1))*art.height)*art.width+Math.floor(sample(0)*art.width));
     if(!tex[at+3])continue;
     depth[o]=z;
     for(let d=0;d<3;d++)buf.data[o*4+d]=light*tex[at+d];
     buf.data[o*4+3]=255;
    }
   }
  }
  ctx.putImageData(buf,0,0);
  const out=createCanvas(192,160),view=out.getContext("2d");view.imageSmoothingQuality="high";view.drawImage(canvas,0,0,192,160);
  fs.writeFileSync(path.join(dst,base?"Pedestal.png":"Ballista.png"),out.toBuffer("image/png"));
 }
}
render().catch(e=>{console.error(e);process.exitCode=1});
