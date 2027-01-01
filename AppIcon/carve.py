"""Cuts a render into a two or three colour print and traces it to vectors."""
import sys,os,numpy as np
from scipy import ndimage as nd
from skimage import measure
from shapely.geometry import Polygon
from render import *
W=2048; CREAM="#e8dabd"; BONE="#dcc3a0"; RED="#9e2319"; DIM="#85705a"; BLACK="#0b0908"
def noise(scale,seed,shape=(W,W),stretch=(1,1)):
    r=np.random.RandomState(seed); h=[max(3,int(s/(scale*st))+4) for s,st in zip(shape,stretch)]
    a=r.rand(*h)*2-1; yy,xx=np.mgrid[0:shape[0],0:shape[1]]; return nd.map_coordinates(a,[yy/(scale*stretch[0])+1,xx/(scale*stretch[1])+1],order=3,mode='reflect')
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def wave(phi): return np.abs(2*(phi-np.floor(phi))-1)      # 0 in the middle of a cut, 1 between
def polydist(x,y,pts,w):
    """distance to a tapering polyline minus its half width"""
    o=np.full(x.shape,9.)
    for (a,b),(wa,wb) in zip(zip(pts,pts[1:]),zip(w,w[1:])):
        a=np.array(a,float);b=np.array(b,float);v=b-a; t=np.clip(((x-a[0])*v[0]+(y-a[1])*v[1])/(v@v),0,1); o=np.minimum(o,np.hypot(x-a[0]-t*v[0],y-a[1]-t*v[1])-(wa+(wb-wa)*t))
    return o
def trace(field,tol=.35,minarea=5):
    f=np.pad(field,2); d=[]; k=1024/W
    for c in measure.find_contours(f,.5):
        c=(c-2)*k
        if len(c)<6: continue
        p=Polygon(c[:,::-1]); 
        if p.area<minarea: continue
        q=list(p.exterior.simplify(tol).coords)[:-1]
        if len(q)>2: d.append("M"+"L".join(f"{x:.1f} {y:.1f}" for x,y in q)+"Z")
    return "".join(d)
class Cut:
    def __init__(s,R,rough=1.0,seed=1):
        s.R=R; s.seed=seed; s.rough=rough; res=R['id'].shape[0]; yy,xx=np.mgrid[0:W,0:W].astype(float); s.x,s.y=xx,yy
        wx=rough*(3.2*noise(46,seed)+1.6*noise(15,seed+1)); wy=rough*(3.2*noise(46,seed+2)+1.6*noise(15,seed+3)); k=res/W
        s.co=[(yy+wy+.5)*k-.5,(xx+wx+.5)*k-.5]
    def f(s,name,i=None):
        a=s.R[name]; a=a if i is None else a[...,i]; return nd.map_coordinates(a,s.co,order=1,mode='nearest')
    def sel(s,*ids): return nd.map_coordinates(nd.gaussian_filter(np.isin(s.R['id'],ids).astype(float),.6),s.co,order=1)>.5
def fin(b,rough=1.0,seed=5,soft=1.5):
    """Ink spreads a little and never sits quite evenly."""
    f=nd.gaussian_filter(b.astype(float),soft); return np.clip(f+rough*(.10*noise(9,seed)+.09*noise(28,seed+1)),0,1)
def svg(layers,bg=BLACK,defs=""):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024"><rect width="1024" height="1024" fill="{bg}"/>'+"".join(f'<path fill="{c}" fill-rule="evenodd" d="{d}"/>' for c,d in layers if d)+'</svg>'
def head(R,lines=50,rough=1.0,seed=1,small=False,gain=1.15,amb=.06,crown='light',eyes='shut',eyeh=1.0,outline=7,crack=True,rimcol=True,headlines=.5,rednose=False):
    """Returns dict of boolean fields: cream, dim, red, and sil (everything that is him)."""
    C=Cut(R,0 if small else rough,seed); m=[C.f('m',i) for i in range(3)]; q=[C.f('q',i) for i in range(3)]
    lam,sh,ao,rim=C.f('lam'),C.f('shadow'),C.f('ao'),C.f('rim'); b=np.clip(lam,0,1)*(.12+.88*sh)*(.45+.55*ao)*gain+amb*ao
    sil=C.sel(1,2,3,4,5,6); mk=C.sel(2); gd=C.sel(3); hd=C.sel(1); pw=C.sel(4); rd=C.sel(5); col=C.sel(6)
    px=2048/W
    b=b+rough*(0 if small else 1)*(.07*noise(60,seed+7)+.05*noise(11,seed+8,stretch=(1,3)))
    wob=rough*(.10*noise(120,seed+9)+.05*noise(30,seed+10)) if not small else 0
    tone=ss(.10,.80,b)
    def cut(phi,t,lo=.10,hi=.90): return np.where(t>hi,True,np.where(t<lo,False,wave(phi)<t))
    L=lines
    if small: cm=b>.30; cg=b>.22; cp=b>.25
    else:
        phi=(m[1]+.34*m[2]+.10*m[0])*L/1.4+wob*3
        cm=cut(phi,tone)
        pg=(q[1]*1.0+.35*q[0])*L*.72+wob*2; tg=ss(.10,.92,b); cg=cut(pg,tg,.12,.90)
        cp=cut((C.f('P',1)+.25*C.f('P',0))*L*.62+wob*2,ss(.06,.6,b),.12,.84)
    # the face
    x,y,z=m; w=eyeh
    ink=np.zeros_like(cm)
    for k in(-1,1):
        u=(x-k*.205)/.145; v=y-.085-.012*k*u*0+.012*(1-u*u)*0
        top=(.030 if eyes=='shut' else .052)*w*np.sqrt(np.clip(1-u*u,0,1)); bot=.020*w*np.sqrt(np.clip(1-u*u,0,1))
        lid=(np.abs(u)<1)&(v<top)&(v>-bot-.010*(1-u*u)); ink|=lid
        if not small:
            ink|=polydist(x,y,[(k*.07,.135),(k*.15,.168),(k*.25,.170),(k*.345,.125)],[.002,.007,.007,.001])<0
            ink|=polydist(x,y,[(k*.10,.035),(k*.20,.012),(k*.31,.030)],[.001,.005,.001])<0
    glow=np.zeros_like(ink)
    for k in(-1,1): glow|=np.hypot(x-k*.205-.012,(y-.085))<(.020 if not small else .047)
    if crack:
        s_=1.9 if small else 1; c1=[(.235,.66),(.175,.50),(.255,.405),(.205,.27),(.232,.215)]
        ink|=polydist(x,y,c1,np.array([.020,.014,.012,.007,.001])*s_)<0
        if not small:
            ink|=polydist(x,y,[c1[1],(.09,.455),(.055,.39)],[.008,.005,.001])<0; ink|=polydist(x,y,[c1[2],(.335,.375),(.37,.32)],[.007,.004,.001])<0
            ink|=polydist(x,y,[(.225,.045),(.245,-.05),(.215,-.11),(.235,-.20)],[.006,.006,.004,.001])<0
    if small: ink|=(polydist(x,y,[(-.045,.14),(-.075,-.06),(-.03,-.135),(.055,-.125)],[.008,.030,.030,.008])<0)
    cm=cm&~ink; 
    o=outline*(1.6 if small else 1)
    er=lambda a,n:nd.distance_transform_edt(a)>n
    cream=(mk&er(mk,o*.25)&cm)|(pw&er(pw,1)&cp)
    if crown=='light': cream|=gd&er(gd|~sil|hd,1)&cg
    near=nd.distance_transform_edt(~mk); cream&=mk|(near>o*1.3)
    d2=nd.distance_transform_edt(~pw&~rd); cream&=pw|rd|(d2>o)|mk|gd
    dim=np.zeros_like(cream)
    if not small:
        hb=ss(.15,.9,np.clip(lam,0,1)*(.3+.7*sh)+.9*ss(.55,1,rim)*ss(-.3,.5,lam))*headlines
        dim=hd&(near>o*2.2)&(wave((q[1]-.12*q[2])*L*.55+wob*2.5)<hb)&(hb>.10)
        dim|=col&er(col,2)&cut((C.f('P',1)*1.5+.2*C.f('P',0))*L*.7,ss(.05,.7,b)*.8)
    red=rd&er(rd,1)&(cp if not small else True)
    if eyes=='red': red=red|(glow&mk&ink)
    elif not small: cream|=glow&mk&ink&(np.hypot(x,y-.085)<.5)&((np.abs(np.abs(x)-.205)<.022))&(np.abs(y-.085)<.012)
    return dict(cream=cream,dim=dim&~cream&~red,red=red&~cream,sil=sil,C=C,gd=gd,hd=hd,mk=mk,b=b,near=near,ink=ink)
def outlineof(sil,w0,w1,seed,thr=-.35):
    """The thin pale line the game draws round black things, broken where the knife slipped."""
    d=nd.distance_transform_edt(~sil); n=noise(70,seed); return (d>w0)&(d<w0+w1*(1+.5*n))&(n>thr)
def save(name,layers,bg=BLACK):
    v=svg([(c,trace(f)) for c,f in layers],bg); open(f'{name}.svg','w').write(v)
