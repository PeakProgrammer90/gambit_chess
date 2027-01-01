"""Makes the icon of the game. Needs numpy, scipy, scikit-image, shapely, pillow and cairosvg.

    cd AppIcon && python3 make_icon.py

It writes icon.svg and icon-small.svg here, and every size that Unity uses to Assets/_Project/Art/AppIcon.
64 pixels and smaller come from the small one.
"""
from carve import *
import io,os,re
import cairosvg
from PIL import Image
RES=int(__import__('os').environ.get('RES',900))
def rr(man,**k):
    import hashlib,pickle,os; h=hashlib.md5(repr((RES,sorted(k.items()),man.H.tolist(),man.M.tolist(),man.ms.tolist(),man.k,man.sp,man.necklace,open('render.py').read())).encode()).hexdigest()[:12]; f=f'cache/{h}.pkl'
    if os.path.exists(f): return pickle.load(open(f,'rb'))
    R=render(man,RES,**k); os.makedirs('cache',exist_ok=True); pickle.dump(R,open(f,'wb')); return R
def grandmaster(small=False):
    """Lit by a candle from below. The small one has no fine lines, they would only turn grey."""
    lt=(.35,-.62,.75)
    if small:
        H=head(rr(Man(mscale=1.34,spikes=.80,pitch=-4),look=(0,3.02,0),cam=(0,2.52,9.5),half=1.76,light=lt),small=True,eyeh=2.3,eyes='red',gain=1.5,outline=6)
        return [(CREAM,fin(H['cream'],0)),("#c02a1e",fin(H['red'],0))]
    H=head(rr(Man(pitch=-4),look=(0,3.10,0),cam=(0,2.32,9.5),half=1.96,light=lt),seed=31,eyes='red',gain=1.25,amb=.02); return [(DIM,fin(H['dim'])),(CREAM,fin(H['cream']|outlineof(H['sil'],2,4,8,.0))),(RED,fin(H['red'],0))]
def sq(r=412,c=512,n=5):   # the continuous corner of macOS, close enough to its own mask
    k=185.4; L,R=c-r,c+r; q=k*.5523*.9
    return f"M{L+k} {L}H{R-k}C{R-k+q+8} {L} {R} {L+k-q-8} {R} {L+k}V{R-k}C{R} {R-k+q+8} {R-k+q+8} {R} {R-k} {R}H{L+k}C{L+k-q-8} {R} {L} {R-k+q+8} {L} {R-k}V{L+k}C{L} {L+k-q-8} {L+k-q-8} {L} {L+k} {L}Z"
def tile(src,dst):
    b=re.search(r'<svg[^>]*>(.*)</svg>',open(src).read(),re.S).group(1);
    v=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024"><defs><clipPath id="t"><path d="{sq()}"/></clipPath></defs><g clip-path="url(#t)"><g transform="translate({512-412} {512-412}) scale({824/1024})">{b}</g></g></svg>'
    open(dst,'w').write(v); return v
here=os.path.dirname(os.path.abspath(__file__)); out=os.path.join(here,'..','Assets','_Project','Art','AppIcon')
save('drawing',grandmaster()); save('drawing-small',grandmaster(True))
big=tile('drawing.svg','icon.svg'); small=tile('drawing-small.svg','icon-small.svg')
for s in(1024,512,256,128,64,48,32,16):
    v=big if s>=128 else small; d=cairosvg.svg2png(bytestring=v.encode(),output_width=s*(1 if s>=512 else 4),output_height=s*(1 if s>=512 else 4))
    im=Image.open(io.BytesIO(d)).convert('RGBA'); 
    if im.width!=s: im=im.convert('RGBa').resize((s,s),Image.LANCZOS).convert('RGBA')
    im.save(os.path.join(out,f'icon_{s}.png'))
