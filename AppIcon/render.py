"""The Grandmaster as a signed distance field: gives true light, shadow and form for the carving."""
import numpy as np
BLACKM,MASK,GOLD,PAWN,REDP,COLLAR=1,2,3,4,5,6
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def ellip(p,c,r):
    q=p-np.array(c); r=np.array(r); k0=np.linalg.norm(q/r,axis=-1); k1=np.linalg.norm(q/r**2,axis=-1)+1e-6; return k0*(k0-1)/k1
def caps(p,a,b,ra,rb):
    a=np.array(a,float);b=np.array(b,float); ba=b-a; t=np.clip(((p-a)@ba)/(ba@ba),0,1)
    return np.linalg.norm(p-a-t[...,None]*ba,axis=-1)-(ra+(rb-ra)*t)
def lathe(p,prof,c=(0,0)):
    ys,rs=zip(*prof); y=p[...,1]; r=np.hypot(p[...,0]-c[0],p[...,2]-c[1])
    d=(r-np.interp(y,ys,rs))*.8; return np.maximum(d,np.maximum(ys[0]-y,y-ys[-1]))
def rot(ax,deg):
    a=np.radians(deg);c,s=np.cos(a),np.sin(a)
    return np.array({'x':[[1,0,0],[0,c,-s],[0,s,c]],'y':[[c,0,s],[0,1,0],[-s,0,c]],'z':[[c,-s,0],[s,c,0],[0,0,1]]}[ax],float)
class Man:
    def __init__(s,yaw=0,pitch=0,roll=0,mask_roll=3,mask_shift=(0,0,0),mask_yaw=0,necklace=False,spikes=1.0,mask_on=True,mscale=1.13,seed=4):
        s.H=rot('z',roll)@rot('x',pitch)@rot('y',yaw); s.c=np.array([0,1.7,0]); s.M=rot('z',mask_roll)@rot('y',mask_yaw); s.ms=np.array(mask_shift,float); s.necklace=necklace; s.sp=spikes; s.on=mask_on; s.k=mscale
        r=np.random.RandomState(seed); s.j=r.rand(12,3)*2-1
    def headlocal(s,p): return (p-s.c)@s.H+s.c      # inverse rotation
    def masklocal(s,p):
        q=s.headlocal(p); c=np.array([0,2.50,.74]); return (q-c-s.ms)@s.M/s.k      # centred on the mask
    def mask(s,p):
        m=s.masklocal(p)
        d=ellip(m,(0,0,0),(.48,.70,.25)); d=smin(d,ellip(m,(0,-.46,.07),(.25,.19,.18)),.10)
        d=smin(d,caps(m,(0,.24,.20),(0,-.07,.335),.040,.064),.060)                 # nose
        d=smin(d,caps(m,(0,-.07,.335),(0,-.125,.30),.062,.040),.02)
        for k in(-1,1):
            d=smin(d,caps(m,(k*.05,.225,.222),(k*.23,.262,.190),.036,.036),.085); d=smin(d,caps(m,(k*.23,.262,.190),(k*.38,.17,.07),.036,.02),.085)   # brow
            d=smin(d,ellip(m,(k*.25,-.10,.115),(.14,.10,.10)),.12)                 # cheek
            d=smin(d,ellip(m,(k*.20,.105,.185),(.115,.060,.045)),.02)             # lids
            d=smin(d,ellip(m,(k*.045,-.095,.30),(.036,.032,.034)),.02)            # nostril wing
        d=np.maximum(d,-(m[...,2]+.07))
        return d*s.k*.8
    def parts(s,p):
        q=s.headlocal(p); out=[]
        out.append((BLACKM,lathe(q,[(1.60,.46),(1.72,.62),(1.80,.48),(2.2,.55),(3.0,.74),(3.45,.86),(3.5,.80),(3.90,.56),(4.06,.25),(4.10,.05)])))
        if s.on: out.append((MASK,s.mask(p)))
        r=np.hypot(q[...,0],q[...,2]); band=np.maximum(np.abs(r-.90)-.045,np.abs(q[...,1]-3.55)-.115)
        for i in range(12):
            a=2*np.pi*i/12; j=s.j[i]; h=(.62 if i%2==0 else .36)*(1+.16*j[0])*s.sp; cx,cz=np.sin(a),np.cos(a)
            band=smin(band,caps(q,(cx*.90,3.58,cz*.90),(cx*(.97+.05*j[1])+.05*j[2],3.72+h*1.25,cz*.97),.088,.006),.02)
        out.append((GOLD,band))
        if s.necklace:
            out.append((BLACKM,lathe(p,[(-1.2,1.75),(-.6,1.42),(.1,1.12),(.8,.92),(1.3,.70),(1.55,.50)])))
            out.append((COLLAR,lathe(p,[(1.44,.60),(1.55,.95),(1.66,.60)])))
            n=7
            for i in range(n):
                t=(i+.5)/n; sag=np.sin(np.pi*t); ax,ay,az=(t-.5)*1.9,1.22-.80*sag-.02,.78+.50*sag
                o=np.array([ax,ay,az]); w=(p-o)/.72; tilt=(t-.5)*-22; w=w@rot('z',tilt)
                d=np.linalg.norm(w-np.array([0,-.13,0]),axis=-1)-.13
                d=np.minimum(d,lathe(w,[(-.74,.20),(-.68,.20),(-.60,.15),(-.42,.085),(-.30,.07),(-.285,.13),(-.25,.13),(-.235,.05)]))
                out.append((REDP if i==4 else PAWN,d*.72))
            for i in range(14):
                f=lambda t:((t-.5)*1.9,1.22-.80*np.sin(np.pi*t),.78+.50*np.sin(np.pi*t)); out.append((COLLAR,caps(p,f(i/14),f((i+1)/14),.014,.014)))
        return out
    def d(s,p):
        b=None
        for _,d in s.parts(p): b=d if b is None else np.minimum(b,d)
        return b
def render(man,res=700,cam=(0,2.75,9.5),look=(0,2.75,0),half=1.75,light=(-.5,.7,.75),dist=9.5):
    """Returns dict of res×res fields. half = half height of the picture at the origin."""
    cam=np.array(cam,float); f=np.array(look,float)-cam; D=np.linalg.norm(f); f/=D; r=np.cross(f,[0,1,0]); r/=np.linalg.norm(r); u=np.cross(r,f)
    g=(np.arange(res)+.5)/res*2-1; X,Y=np.meshgrid(g,-g); dirs=f+(X[...,None]*r+Y[...,None]*u)*half/D; dirs/=np.linalg.norm(dirs,axis=-1,keepdims=True)
    dirs=dirs.reshape(-1,3); N=len(dirs); t=np.full(N,D-2.6); act=np.arange(N); hit=np.zeros(N,bool); near=np.full(N,9.)
    for i in range(110):
        p=cam+dirs[act]*t[act][:,None]; d=man.d(p); near[act]=np.minimum(near[act],d); t[act]+=d*.9
        h=d<.0012; hit[act[h]]=True; act=act[(~h)&(t[act]<D+2.2)]
        if len(act)==0: break
    I=np.where(hit)[0]; P=cam+dirs[I]*t[I][:,None]
    ids=np.zeros(N,int); best=np.full(len(I),9.); who=np.zeros(len(I),int)
    for k,d in man.parts(P): m=d<best; best[m]=d[m]; who[m]=k
    ids[I]=who; e=.004; n=np.stack([man.d(P+np.eye(3)[a]*e)-man.d(P-np.eye(3)[a]*e) for a in range(3)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True)+1e-9
    L=np.array(light,float); L/=np.linalg.norm(L)
    sh=np.ones(len(I)); tt=np.full(len(I),.03); a=np.arange(len(I)); O=P+n*.012
    for i in range(38):
        d=man.d(O[a]+L*tt[a][:,None]); sh[a]=np.minimum(sh[a],np.clip(14*d/tt[a],0,1)); tt[a]+=np.clip(d,.015,.3); a=a[(sh[a]>.01)&(tt[a]<3)]
        if len(a)==0: break
    ao=np.ones(len(I))
    for h in(.05,.13): ao-=np.clip(h-man.d(P+n*h),0,1)*2.2
    def F(v,fill=0.): o=np.full((N,)+v.shape[1:],fill,float); o[I]=v; return o.reshape((res,res)+v.shape[1:])
    return dict(id=ids.reshape(res,res),lam=F(np.clip(n@L,-1,1),-1),shadow=F(sh),ao=F(np.clip(ao,0,1)),P=F(P),n=F(n),rim=F(1-np.abs((n*-dirs[I]).sum(-1))),m=F(man.masklocal(P),9.),q=F(man.headlocal(P)),near=near.reshape(res,res),facing=F((n*-dirs[I]).sum(-1)))
