from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
import random, math, re
out=Path('output/perlica-preview-20261214')
src=Path('Content/Items/Weapons/Endfield/Perlica')
cs=(src/'WandererVisuals.cs').read_text(encoding='utf-8-sig')
start=int(re.search(r'EntryTicks = (\d+)',cs)[1])
dist=float(re.search(r'EntryDistance = ([\d.]+)',cs)[1])
reach=int(re.search(r'cursorRange = (\d+)',(src/'WandererProjectiles.cs').read_text(encoding='utf-8-sig'))[1])
debris=Image.open(src/'WandererSalvage.png').convert('RGBA')
W,H=1024,590
land=458
def font(n,bold=False): return ImageFont.truetype('C:/Windows/Fonts/'+('msyhbd.ttc' if bold else 'msyh.ttc'),n)
def txt(d,xy,s,size=20,c='#f1f4f8',bold=False): d.text(xy,s,font=font(size,bold),fill=c)
def trim(x): return max(0,min(1,x))
def rgba(c,a): return (*c,int(trim(a)*255))
gold=(255,182,65); core=(255,248,211); dust=(135,119,102)
def base(t):
 im=Image.new('RGB',(W,H)); d=ImageDraw.Draw(im)
 rng=random.Random(15)
 for y in range(H):
  u=trim((y-58)/400)
  d.line((0,y,W,y),fill=(int(13+14*u),int(20+13*u),int(31+8*u)))
 for x in range(38,1000,17):
  y=rng.randint(117,360); c=rng.choice(['#344452','#293949','#3d4c5c'])
  d.rectangle((x,y,x+1,y+1),fill=c)
 for layer in range(3):
  points=[(x,int(393-layer*14 + math.sin(x*.008+layer)*24+math.sin(x*.031+layer)*13)) for x in range(-10,W+20,12)]
  d.polygon(points+[(W,land+1),(0,land+1)],fill=['#19242f','#202d36','#293740'][layer])
 for x in range(W//16):
  col=rng.choice(['#3b3734','#413a38','#353238','#38343a'])
  for j in range(5):
   sx=x*16; sy=land+j*16
   d.rectangle((sx,sy,sx+15,sy+15),fill=col,outline='#2c292e')
   if j==0:d.line((sx,sy,sx+15,sy),fill='#7c6548',width=2)
 d.rectangle((0,0,W,61),fill='#0b111c')
 d.line((0,61,W,61),fill='#2e3b49')
 d.rectangle((0,538,W,H),fill='#0b111c')
 d.line((0,538,W,538),fill='#2e3b49')
 return im
def actor(d,x,y,boss=False):
 if boss:
  d.polygon([(x-39,y-19),(x-49,y-61),(x-22,y-102),(x+9,y-116),(x+44,y-84),(x+54,y-37),(x+28,y)],fill='#414658',outline='#99a4bd',width=3)
  d.line([(x-27,y-46),(x-10,y-75),(x+17,y-84),(x+30,y-59),(x+18,y-32)],fill='#8690ac',width=4)
  d.rectangle((x+12,y-71,x+19,y-64),fill='#f6f0cb')
 else:
  d.polygon([(x-24,y),(x-27,y-20),(x-15,y-39),(x+12,y-39),(x+27,y-23),(x+24,y)],fill='#42655d',outline='#adc2a2',width=2)
  d.rectangle((x-8,y-24,x-4,y-20),fill='#f6e7b4');d.rectangle((x+5,y-24,x+9,y-20),fill='#f6e7b4')
def player(d):
 x,y=150,land
 d.rectangle((x-11,y-50,x+9,y-38),fill='#d7bd88');d.rectangle((x-13,y-55,x+10,y-48),fill='#313845')
 d.rectangle((x-11,y-37,x+15,y-18),fill='#e9dfba');d.rectangle((x-8,y-18,x-1,y),fill='#636e83')
 d.rectangle((x+5,y-18,x+11,y),fill='#636e83');d.line((x+7,y-30,x+42,y-42),fill='#e2a640',width=4)
def lightning(d,xy1,xy2,seed,width=4,alpha=1,split=False):
 rng=random.Random(seed); (x0,y0),(x1,y1)=xy1,xy2
 pts=[xy1]
 for i in range(1,18):
  t=i/18; pts.append((x0+(x1-x0)*t+rng.uniform(-18,18)*math.sin(math.pi*t),y0+(y1-y0)*t))
 pts.append(xy2)
 for w,a,c in [(width*8,.17,gold),(width*4,.34,gold),(width*2,.65,gold),(width,1,core)]:
  d.line(pts,fill=rgba(c,alpha*a),width=max(1,int(w)),joint='curve')
 if split:
  for j,k in [(6,-1),(10,1),(13,-1)]:
   a=pts[j]; b=(a[0]+k*rng.randint(22,67),a[1]+rng.randint(12,42))
   d.line([a,((a[0]+b[0])/2+7,(a[1]+b[1])/2),b],fill=rgba(gold,.52*alpha),width=2)
def flare(d,x,y,rx,ry,i=1):
 d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=rgba(gold,i*.5))
 d.ellipse((x-rx*.43,y-ry*.45,x+rx*.43,y+ry*.45),fill=rgba(core,i))
def post(im,fx):
 soft=fx.filter(ImageFilter.GaussianBlur(16))
 rgb=Image.new('RGB',im.size); rgb.paste(soft,mask=soft.getchannel('A'))
 return Image.alpha_composite(ImageChops.add(im,rgb,.99).convert('RGBA'),fx)
def title(im,n,s,footer):
 d=ImageDraw.Draw(im)
 txt(d,(26,15),n,23,'#ffce75',True);txt(d,(79,14),s,24,'#faf8ed',True)
 txt(d,(759,20),'离线演出预览 · 非游戏实拍',16,'#aab9ce')
 txt(d,(27,552),footer,17,'#bac9d8')
 return im.convert('RGB')
def battle(boss):
 im=base(0); d=ImageDraw.Draw(im); player(d)
 pts=[(610,land-65)]*3 if boss else [(402,land-24),(588,land-24),(777,land-24)]
 if boss: actor(d,610,land,True)
 else:
  for x,y in pts: actor(d,x,land)
 fx=Image.new('RGBA',im.size); f=ImageDraw.Draw(fx)
 for i,(x,y) in enumerate(pts):
  sx=x+([0,-155,155][i] if boss else [-32,-62,69][i])
  lightning(f,(sx,74),(x,y),93+i*79,4,1,True)
  f.ellipse((x-63,y+3,x+63,y+26),outline=rgba(gold,.45),width=3)
  flare(f,x,y,40,16,.9)
 im=post(im,fx)
 return title(im,'02' if boss else '01','右键战技 · 三雷汇击首领' if boss else '右键战技 · 三道落雷各打一名敌人',
 '三雷同一落点、同一时间；总单体伤害沿用原战技。' if boss else '围绕准星选最多三名不同敌人；只伤害所选目标。')
def orbit(after,n,label):
 im=base(after); d=ImageDraw.Draw(im); player(d); x,y=689,land-12
 actor(d,722,land)
 fx=Image.new('RGBA',im.size); f=ImageDraw.Draw(fx)
 axis=(.407,.914)
 u=trim((after+start)/start)**2.4
 head=(x-axis[0]*dist*(1-u),y-axis[1]*dist*(1-u))
 entry=(x-axis[0]*dist,y-axis[1]*dist)
 if after<0:
  portal=(max(114,entry[1]+115),entry[0]+12)
  ep=(portal[1],portal[0])
  # The shot is framed to keep the portal and the oblique debris visible.
  hy=max(130,head[1]+75); hp=(head[0],hy)
  for i in range(3):
   a=55-i*10;b=24-i*4
   f.arc((ep[0]-a,ep[1]-b,ep[0]+a,ep[1]+b),20+i*55,302+i*10,fill=rgba(gold,.9-i*.15),width=3)
  lightning(f,(hp[0]-105,70),hp,117,4,1,True)
  f.line([(hp[0]-126,71),(hp[0]+9,hp[1]-6)],fill=rgba((199,84,79),.7),width=3)
  sprite=debris.resize((189,77),Image.Resampling.NEAREST).rotate(-65+24*(1-u),expand=True,resample=Image.Resampling.BICUBIC)
  im=post(im,fx)
  im.alpha_composite(sprite,(int(hp[0]-sprite.width/2),int(hp[1]-sprite.height/2)))
  d=ImageDraw.Draw(im);d.ellipse((x-105,y-13,x+105,y+23),outline='#765839',width=3)
 else:
  power=1-trim(after/18); fade=1-trim(after/48)
  if fade>0:lightning(f,(x-205,68),(x,y),77,7,fade,True)
  spread=trim((after+2)/27)**.56
  for i in range(3):
   a=(293-i*45)*spread;b=(61-i*8)*spread
   f.ellipse((x-a,y-b*.50,x+a,y+b*.50),outline=rgba(gold,(1-trim(after/36))*(.92-i*.18)),width=4-i)
  rng=random.Random(603)
  for i in range(39):
   s=rng.choice((-1,1)); dx=rng.randrange(30,318); dy=rng.randrange(12,174)
   q=spread*.77+.23
   px=x+s*dx*q; py=y-dy*q+(after*.3)
   f.line([(px,py),(px-s*max(5,22*fade),py+max(5,8*fade))],fill=rgba(gold,fade*rng.uniform(.27,.95)),width=rng.randint(1,4))
  cloud=Image.new('RGBA',im.size); cd=ImageDraw.Draw(cloud)
  cd.ellipse((x-123,y-9,x+123,y+14),fill=rgba((30,24,23),.9))
  for i in range(21):
   s=rng.choice((-1,1)); dx=rng.randint(28,260); rr=rng.randint(15,45)*(.45+spread)
   xx=x+s*dx*spread; yy=y-rng.randint(12,93)*spread
   cd.ellipse((xx-rr,yy-rr*.53,xx+rr,yy+rr*.53),fill=rgba(dust,(1-trim(after/82))*.27))
  im=Image.alpha_composite(im.convert('RGBA'),cloud.filter(ImageFilter.GaussianBlur(9))).convert('RGB')
  flare(f,x,y,236*power+22,18*power+4,power)
  if after<12: flare(f,x,y-61,26*power+3,105*power,.78*power)
  im=post(im,fx)
  if after<13:
   sprite=debris.resize((189,77),Image.Resampling.NEAREST).rotate(-66,expand=True,resample=Image.Resampling.BICUBIC)
   alpha=sprite.getchannel('A').point(lambda z:int(z*(1-after/14)));sprite.putalpha(alpha)
   im.alpha_composite(sprite,(x-sprite.width//2-12,y-sprite.height//2-38))
 info=f'相对撞击 {after:+d} 帧 / 60 FPS    ·    按官方演示重绘 · 非原包素材'
 return title(im,n,label,info)
frames=[battle(False),battle(True),orbit(-13,'03','终结技 · 传送与斜降'),orbit(2,'04','终结技 · 撞击白闪与金色冲击环'),orbit(23,'05','终结技 · 扬尘与残火')]
for i,im in enumerate(frames,1): im.save(out/f'perlica-{i:02d}.png',optimize=True)
for name,seq in [('perlica-lightning',frames[:2]),('perlica-orbital',frames[2:])]:
 sheet=Image.new('RGB',(W,len(seq)*H+(len(seq)-1)*8),'#070c15')
 for j,im in enumerate(seq):sheet.paste(im,(0,j*(H+8)))
 sheet.save(out/f'{name}.png',optimize=True)
print('5 frames, 2 sheets',out.resolve())