// Offline export from the supplied local library. Usage: node Tools/AdvancedCast.cjs <library>
// Only Faust and Mephisto: node Tools/AdvancedCast.cjs <library> --duo <extracted ZIP root>
// Only Furnace's Finale: node Tools/AdvancedCast.cjs <library> --furnace <extracted ZIP root>
// Run from the mod root. No JS/Spine runtime is needed by the game.
const fs=require("node:fs"), path=require("node:path"), root=process.argv[2];
const lib=path.join(root,"技术资料/node_modules"), S=require(path.join(lib,"@pixi-spine/runtime-3.8")), B=require(path.join(lib,"@pixi-spine/base"));
const dst=process.argv[3]==="--trials" ? "../ArknightsLostAndFound/Assets/Advanced" : "Assets/Advanced";
fs.mkdirSync(dst,{recursive:true});
// The front rigs use several different names for the emitter. Keep it in the same
// coordinate system as the deformed mesh, including IK and animation constraints.
const sockets={Faust:"Muzzle",Mephisto:"Muzzle",FurnaceAmiya:"Muzzle",Closure:"F_Muzzle_B",Entelechia:"F_Weapon_Ae",Blaze:"F_Weapon_3_43",
 Gavial:"F_Fx",Ulpianus:"F_Weapon",TexasAlter:"F_Weapon_A",Carnelian:"F_Weapon",
 Nian:"F_Weapon",Mudrock:"F_Hammer",Chen:"F_Red Weapon",Lin:"F_R_Handweapon",Bagpipe:"F_Weapon_III"};
function socket(sk,name){
 const b=sk.findBone(sockets[name]||"F_Muzzle");
 if(!b||!b.active||!Number.isFinite(b.worldX+b.worldY))return [0,0];
 return [b.worldX,b.worldY];
}
function atlas(dir,base) {
  const regions=new Map();
  let r;
  for(const line of fs.readFileSync(path.join(dir,base+".atlas"),"utf8").trim().split(/\r?\n/).slice(1)){
    if(!line.trim()) continue;
    if(!line.includes(":")){r={};regions.set(line.trim(),r);continue}
    if(!r)continue;
    let [k,v]=line.trim().split(":"),[a,b]=v.split(",").map(Number)
    if(k=="rotate")r.rot=v.trim()=="true"?90:v.trim()=="false"?0:a;
    if(k=="xy"){r.x=a;r.y=b}
    if(k=="size"){r.width=a;r.height=b}
    if(k=="orig"){r.originalWidth=a;r.originalHeight=b}
    if(k=="offset"){r.offsetX=a;r.offsetY=b}
  }
  return regions;
}
// The enemy atlas uses hashed filenames and has no operator card. Only export
// this rig when explicitly requested, without rebaking the normal roster.
function bakeFurnace(source){
 if(!source)throw Error("Expected the extracted Furnace's Finale ZIP root");
 const dir=path.join(source,"F/refs/arts/enm_art_19.ab");
 const files=fs.readdirSync(dir);
 function file(ext){
  const matches=files.filter(x=>x.startsWith("enemy_2092_skzamy")&&x.endsWith(ext));
  if(matches.length!==1)throw Error("Expected one skzamy "+ext+" in "+dir);
  return matches[0];
 }
 const regions=atlas(dir,file(".atlas").slice(0,-6));
 const tex=fs.readFileSync(path.join(dir,file(".png")));
 const data=new S.SkeletonBinary(new S.AtlasAttachmentLoader({findRegion:n=>regions.get(n.trim())})).readSkeletonData(fs.readFileSync(path.join(dir,file(".skel"))));
 const clips=data.animations.filter(a=>a.duration>0).map(a=>a.name).join(" ");
 exportRig("FurnaceAmiya",clips,data,tex,"A_Idle");
 fs.writeFileSync(path.join(dst,"FurnaceAmiya.png"),tex);
}
function bake(base,name,clips){
 const folder=path.join(root,"F/chararts",base+".ab/Spine"),dir=path.join(folder,fs.readdirSync(folder).find(x=>x.startsWith("Front_")));
 const regions=atlas(dir,base),tex=fs.readFileSync(path.join(dir,base+".png"));
 fs.writeFileSync(path.join(dst,name+".png"),tex);
 const data=new S.SkeletonBinary(new S.AtlasAttachmentLoader({findRegion:n=>regions.get(n.trim())})).readSkeletonData(fs.readFileSync(path.join(dir,base+".skel")));
 const idleArt=JSON.parse(fs.readFileSync(path.join(dir,"actions.json"),"utf8")).actions.find(a=>a.name=="Idle"); fs.copyFileSync(path.join(dir,idleArt.png),path.join(dst,name+"Card.png"));
 exportRig(name,clips,data,tex,"Idle");
}
function exportRig(name,clips,data,tex,idleLabel){
 const enemy=['FurnaceAmiya','Faust','Mephisto'].includes(name);
 const W=tex.readUInt32BE(16),H=tex.readUInt32BE(20);
 const keys=new Map(),shapes=[],anim=[];
 function frame(a,t){
  let sk=new S.Skeleton(data);
  a.apply(sk,-1,t,false,[],1,B.MixBlend.setup,B.MixDirection.mixIn);
  sk.updateWorldTransform();
  const verts=[],coords=[],tris=[],order=[];
  let bottom=-Infinity,top=Infinity,left=Infinity,right=-Infinity;
  for(let s of sk.drawOrder){
   let p=s.getAttachment(),r=p?.region;
   if(!r||!s.bone.active||s.color.a*p.color.a<.005) continue;
   let v=[],uv,tr;
   if(p instanceof S.RegionAttachment){p.updateOffset();p.computeWorldVertices(s,v,0,2);uv=[0,1,0,0,1,0,1,1];tr=[0,1,2,0,2,3]}
   else if(p instanceof S.MeshAttachment){p.computeWorldVertices(s,0,p.worldVerticesLength,v,0,2);uv=p.regionUVs;tr=p.triangles}
   else continue;
   order.push(p.id);
   for(let idx of tr)tris.push(verts.length/3+idx);
   for(let i=0;i<v.length;i+=2){
    let x=v[i],y=v[i+1];
    bottom=Math.max(bottom,y);top=Math.min(top,y);left=Math.min(left,x);right=Math.max(right,x);
    verts.push(x,y,Math.round(255*s.color.a*p.color.a));
    let u=uv[i]*r.width,w=uv[i+1]*r.height;
    // The packed enemy uses trimmed mesh UVs and all four atlas orientations.
    if(enemy && p instanceof S.MeshAttachment){
     u=uv[i]*r.originalWidth-r.offsetX;
     w=uv[i+1]*r.originalHeight-(r.originalHeight-r.height-r.offsetY);
    }
    if(r.rot===90) [u,w]=[w,r.width-u];
    else if(enemy && r.rot===180) [u,w]=[r.width-u,r.height-w];
    else if(enemy && r.rot===270) [u,w]=[r.height-w,u];
    coords.push((r.x+u)/W,(r.y+w)/H);
   }
  }
  let key=order.join(","),shape=keys.get(key);
  if(shape===undefined){shape=shapes.length;keys.set(key,shape);shapes.push({coords,tris})}
  if(!verts.length)return null; if(!verts.every(Number.isFinite))throw Error(a.name+" "+t);
  return {verts,shape,bottom,top,left,right,pin:socket(sk,name)};
 }
 const idle=frame(data.findAnimation(idleLabel),0);
 console.log(name, idle.left,idle.top,idle.right,idle.bottom);
 for(let label of clips.split(" ")){
   let a=data.findAnimation(label),n=Math.max(1,Math.round(a.duration*30)),frames=[];
   const hit=a.timelines.flatMap(t=>t.events||[]).find(e=>e.data.name=="OnAttack");
   for(let i=0;i<n;i++){const value=frame(a,i*a.duration/n);if(value)frames.push(value)}
   if(!frames.length) throw Error(name+" "+label);console.log(label,frames.length,Math.round(Math.max(...frames.map(v=>v.bottom))),Math.round(Math.min(...frames.map(v=>v.top))),Math.round(frames[0].bottom));anim.push({label,frames,hit:Math.min((frames.length-1)/30, hit?.time??0)});
 }
 let b=Buffer.alloc(32<<20),o=0;
 function u(n){if(!Number.isFinite(n))throw Error("NaN");o=b.writeUInt16LE(Math.round(n),o)}
 function f(n){o=b.writeFloatLE(n,o)}
 u(shapes.length);
 for(let {coords,tris} of shapes){
   u(coords.length/2);u(tris.length);
   for(let c of coords)f(c);
   for(let j of tris)u(j);
 }
 u(anim.length)
 for(let {label,frames,hit} of anim){
   b[o++]=label.length;o+=b.write(label,o);u(frames.length);f(hit);
   for(let {shape,verts,pin} of frames){
    u(shape);
    f(pin[0]);f(pin[1]);
    for(let j=0;j<verts.length;j+=3){
     o=b.writeInt16LE(Math.round(verts[j]*4),o);
     o=b.writeInt16LE(Math.round(verts[j+1]*4),o);
     b[o++]=verts[j+2];
    }
   }
 }
 console.log(name,shapes.length,anim.length,o);
 fs.writeFileSync(path.join(dst,name+".mesh"),b.subarray(0,o));
}
// 5-10 enemy atlases have separate RGB and alpha exports. The original filenames
// include a signed Unity path ID, so match by stem and retain the exported UVs.
async function bakeDuo(source) {
 const {createCanvas,loadImage}=require(path.join(lib,"@napi-rs/canvas"));
 const dir=path.join(source,"F/refs/arts/enm_art_16.ab");
 const art="Content/NPCs/Enemy/FaustAndMephisto/Assets";
 fs.mkdirSync(art,{recursive:true});
 const files=fs.readdirSync(path.join(source,"F"),{recursive:true});
 for(const effect of "faust_01 faust_02 gongjian_02 yumao_01 star_02 star_04 star_05 star_10 star_12 ray_01 ray_06 ray_15 trail_05 trail_08 trail_09 trail_34 trail_57 smoke_26 object_04 fire_20".split(" ")){
  const f=files.find(f=>path.basename(f).startsWith(effect+"__")&&f.endsWith(".png"));
  fs.copyFileSync(path.join(source,"F",f),path.join(art,effect+".png"));
 }
 const signal=createCanvas(32,32),g=signal.getContext("2d");
 g.imageSmoothingQuality="high";
 g.drawImage(await loadImage(path.join(source,"F",files.find(f=>path.basename(f).startsWith("skill_icon_sktok_ballis__")))),0,0,32,32);
 fs.writeFileSync(path.join(art,"Signal.png"),signal.toBuffer("image/png"));
 for(const [id,name,clips] of [["enemy_1508_faust","Faust","Idle Attack Skill_1 Skill_2 Die"],
                              ["enemy_1507_mephi","Mephisto","Idle Move Attack Die"]]){
  const file=(prefix,ext,folder=dir)=>{
   const found=fs.readdirSync(folder).filter(f=>f.startsWith(prefix+"__")&&f.endsWith(ext));
   if(found.length!==1)throw Error(prefix);
   return path.join(folder,found[0]);
  };
  const regions=atlas(dir,path.basename(file(id+".atlas",".atlas"),".atlas"));
  const data=new S.SkeletonBinary(new S.AtlasAttachmentLoader({findRegion:n=>regions.get(n.trim())}))
   .readSkeletonData(fs.readFileSync(file(id+".skel",".skel")));
  const rgb=await loadImage(file(id,".png")),alpha=await loadImage(file(id+"[alpha]",".png"));
  const w=rgb.width,h=rgb.height,canvas=createCanvas(w,h),ctx=canvas.getContext("2d");
  ctx.drawImage(rgb,0,0);
  const pixels=ctx.getImageData(0,0,w,h);
  ctx.drawImage(alpha,0,0);
  const mask=ctx.getImageData(0,0,w,h);
  // RawImg preserves RGB. Pack premultiplied alpha for the shared rig renderer.
  for(let i=0;i<w*h*4;i+=4){
   const a=mask.data[i];
   for(let j=0;j<3;j++)pixels.data[i+j]*=a/255;
   pixels.data[i+3]=a;
  }
  ctx.putImageData(pixels,0,0);
  const tex=canvas.toBuffer("image/png");
  exportRig(name,clips,data,tex,"Idle");
  fs.writeFileSync(path.join(dst,name+".png"),tex);
  const icon=await loadImage(file(id,".png",path.join(source,"F/spritepack/icon_enemies_2.ab")));
  for(const size of [30,54]){
   const card=createCanvas(size,size),g=card.getContext("2d");
   g.imageSmoothingQuality="high";
   if(size===30)g.drawImage(icon,23,3,114,114,0,0,size,size);
   else g.drawImage(icon,0,0,size,size);
   fs.writeFileSync(path.join(art,name+(size===30?"_Head_Boss":"")+".png"),card.toBuffer("image/png"));
  }
 }
}
if(process.argv[3]==="--duo"){
 bakeDuo(process.argv[4]).catch(e=>{console.error(e);process.exitCode=1});
 return;
}
if(process.argv[3]==="--furnace"){
 bakeFurnace(process.argv[4]);
 process.exit(0);
}
// Trials use the same front rigs as the terminal. Rosmontis is already in its roster.
if(process.argv[3]==="--trials"){
 bake("char_002_amiya","Amiya","Idle Attack Skill Skill_Begin Skill_End Skill_2 Skill_2_Begin Skill_2_End Stun");
 bake("char_1001_amiya2","AmiyaGuard","Idle Attack Skill_1 Skill_2 Skill_2_Idle Skill_2_Loop Skill_2_End");
 process.exit(0);
}
// Original front and side plates of Rosmontis's tactical equipment.
const props=path.join(root,"F/battle/prefabs/effects/rosmon.ab");
for(const k of ["01","03","04","05"]){
 const file=fs.readdirSync(props).find(x=>x.startsWith("rosmon_xxx_wuqi_"+k+"__")&&x.endsWith(".png"));
 fs.copyFileSync(path.join(props,file),path.join(dst,"RosmontisPlate"+k+".png"));
}
bake("char_1035_wisdel","Wisadel","Idle Start Attack_A Attack_B Attack_C Attack_Down_A Attack_Down_B Attack_Down_C Skill_2_Begin Skill_2_Loop Skill_2_Idle Skill_2_End Skill_2_Overload_Begin Skill_2_Overload_Loop Skill_2_Overload_Idle Skill_2_Overload_End Skill_3_Begin Skill_3_Loop Skill_3_Idle Skill_3_End Skill_Down_3_Loop Skill_Down_3_Idle");
bake("char_391_rosmon","Rosmontis","Idle Start Attack_A Attack_B Skill_2 Skill_3_Begin Skill_3_Loop Skill_3_End");
bake("char_1042_phatm2","Tragodia","Idle Start Attack_1 Attack_2 Skill_1 Skill_2_Begin Skill_2_Idle Skill_2_Loop_1 Skill_2_Loop_2 Skill_3_Begin Skill_3_Loop Skill_3_End");


bake("char_4228_closur","Closure","Idle Start Attack_Begin Attack_End Attack_Loop Attack_Down_Loop Skill_2_Begin Skill_2_Idle Skill_2_Loop Skill_2_End Skill_3_Begin Skill_3_Idle Skill_3_Loop Skill_3_End Skill_Down_2_Loop Skill_Down_3_Loop");
bake("char_4046_ebnhlz","Ebenholz","Idle Start Attack Attack_Charge Skill_1_Begin Skill_1_Charge Skill_1_Idle Skill_1_Loop Skill_1_End Skill_2 Skill_3_A Skill_3_B Skill_3_C Skill_3_Charge");
bake("char_4182_oblvns","Oblivionis","Idle Start Attack Combat Skill_1 Skill_2_Idle_A Skill_2_Idle_B Skill_2_Loop_A Skill_2_Loop_B Skill_2_Trans_A Skill_2_Trans_B Skill_3_Begin Skill_3_Idle Skill_3_Loop Skill_3_End");
bake("char_1028_texas2","TexasAlter","Idle Start Start_3 Attack Skill_2_Idle Skill_2_Loop Skill_2_End Skill_3_Idle Skill_3_Loop Skill_3_End");

async function art(){
 const C=require(path.join(lib,"@napi-rs/canvas"));
 const files=fs.readFileSync("Tools/AdvancedTextures.txt","utf8").trim().split(/\r?\n/);
 const sheet=C.createCanvas(8*196,Math.ceil(files.length/8)*196),g=sheet.getContext('2d');
 for(const [i,f] of files.entries()){
   let im=await C.loadImage(path.join(root,f.trim()));
   g.drawImage(im,i%8*196+2,Math.floor(i/8)*196+2,192,192);
 }
 fs.writeFileSync(path.join(dst,"Effects.png"),sheet.toBuffer("image/png"));
 const icon=C.createCanvas(46,42),ctx=icon.getContext("2d");
 function rect(c,x,y,w,h){ctx.fillStyle=c;ctx.fillRect(x,y,w,h)}
 rect("#101221",2,4,42,34);rect("#101221",0,8,46,26);rect("#b2c7df",4,6,38,29);
 rect("#4f6988",2,10,42,21);rect("#242d45",4,8,38,25);rect("#112037",7,10,32,21);
 for(let i=0;i<7;i++){
  rect("#78ecee",8+i*5,28,3,2);rect("#205767",8+i*5,12,3,14);
 }
 for(let i=0;i<7;i++){
  let y=11+i*2;rect("#effbff",22-i*2,y,3,2);rect("#78ecee",22+i*2,y,3,2);
 }
 rect("#fff5b2",21,17,5,9);rect("#ffd374",18,19,11,3);rect("#fffce5",21,16,5,6);
 rect("#ffad57",4,4,11,3);rect("#ffad57",31,34,11,3);rect("#faf1d3",40,10,2,7);
 fs.writeFileSync(path.join(dst,"Terminal.png"),icon.toBuffer("image/png"))
}
art();

bake("char_4010_etlchi","Entelechia","Idle Start Attack Skill_1 Skill_2_Begin Skill_2_End Skill_2_Loop Skill_3_Begin Skill_3_End Skill_3_Idle Skill_3_Loop_A Skill_3_Loop_B");
bake("char_300_phenxi","Fiammetta","Idle Start Attack Skill_2_Begin Skill_2_End Skill_2_Idle Skill_2_Loop Skill_Begin Skill_End Skill_Idle Skill_Loop");
bake("char_010_chen","Chen","Idle Start Attack Attack_End Attack_Pre Skill Skill_2 Skill_3 Skill_End Skill_End_2 Skill_End_3");
bake("char_1026_gvial2","Gavial","Idle Start Attack Skill_1 Skill_2_Begin Skill_2_End Skill_2_Idle Skill_2_Loop Skill_2_Loop_Down Skill_3");
bake("char_1020_reed2","Reed","Idle Start Attack Skill_2 Skill_3_Attack Skill_3_Begin Skill_3_End Skill_3_Loop");
bake("char_450_necras","Necrass","Idle Start Attack Skill_1 Skill_2_Begin Skill_2_End Skill_2_Loop Skill_3_Begin Skill_3_End Skill_3_Idle Skill_3_Loop");
bake("char_426_billro","Carnelian","Idle Start Skill_2_Begin Skill_2_End Skill_2_Idle Skill_2_Loop Skill_Begin Skill_End Skill_Idle Skill_Loop");
bake("char_2012_typhon","Typhon","Idle Start Attack_Begin Attack_End Attack_Loop Attack_Down_Loop Skill_2_1_Begin Skill_2_1_End Skill_2_1_Loop Skill_2_2_Begin Skill_2_2_Idle Skill_2_2_Loop Skill_3_Begin Skill_3_End Skill_3_Idle Skill_3_Loop");
bake("char_222_bpipe","Bagpipe","Idle Start Attack_Begin Attack_End Attack_Loop Attack_Loop_Down Skill Skill_2_Begin Skill_2_End Skill_2_Loop Skill_2_Loop_Down Skill_Down");
bake("char_4145_ulpia","Ulpianus","Idle Start Attack Skill_1_Begin Skill_1_End Skill_1_Loop Skill_2_Begin Skill_2_Idle Skill_2_Loop Skill_3_Back Skill_3_Begin Skill_3_End Skill_3_Loop");
bake("char_4080_lin","Lin","Idle Start Skill_1_Begin Skill_1_End Skill_1_Idle Skill_1_Loop Skill_2_Begin Skill_2_End Skill_2_Loop Skill_3_Attack_A Skill_3_Attack_B Skill_3_Attack_C Skill_3_Begin Skill_3_End Skill_3_Idle");
bake("char_2014_nian","Nian","Idle Start Attack_Begin Attack_End Attack_Loop Skill_1_Begin Skill_1_End Skill_1_Loop Skill_2_Begin Skill_2_End Skill_2_Idle Skill_2_Loop");
bake("char_017_huang","Blaze","Idle Start Attack Attack_Down Skill_1 Skill_1_Begin Skill_1_Down Skill_1_Idle Skill_2_Begin Skill_2_Loop Skill_2_Loop_Down Skill_2_Loop_End");
bake("char_311_mudrok","Mudrock","Idle Start Attack Skill_1 Skill_2_Attack Skill_2_Awake Skill_2_Begin Skill_2_End Skill_2_Idle Skill_2_Sleep");


