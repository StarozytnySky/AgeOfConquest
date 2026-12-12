"""Generate original CK-inspired environment samples; no external artwork inputs."""
from pathlib import Path
import numpy as np
try:
    from PIL import Image, ImageDraw, ImageFilter
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None

ROOT = Path(__file__).resolve().parents[1] / "Assets/Game/Prototype/Resources"
N = 512

def noise(rng, size):
    """Periodic smoothly interpolated value noise."""
    a = rng.random((size, size))
    t = np.arange(N) * size / N
    k = t.astype(int)
    u = t-k
    u = u*u*(3-2*u)
    v = a[k[:,None],k[None,:]]*(1-u[None,:])+a[k[:,None],(k+1)[None,:]%size]*u[None,:]
    w = a[(k+1)[:,None]%size,k[None,:]]*(1-u[None,:])+a[(k+1)[:,None]%size,(k+1)[None,:]%size]*u[None,:]
    return v*(1-u[:,None])+w*u[:,None]

def terrain():
    target = ROOT / "AocClassicTerrain"
    target.mkdir(exist_ok=True)
    colors = {"Grass":(100,111,63),"Meadow":(119,124,73),"DryGrass":(128,115,70),
              "Earth":(118,94,67),"Rock":(111,107,94),"Sand":(151,133,98),
              "Road":(133,109,77),"Snow":(184,191,185)}
    for index,(name,color) in enumerate(colors.items()):
        r = np.random.default_rng(7200+index)
        a,b,c,d = [noise(r,s) for s in (5,19,64,160)]
        value=(a-.5)*.24+(b-.5)*.26+(c-.5)*.24+(d-.5)*.13+r.normal(0,.026,(N,N))
        if name=="Rock":
            value += np.clip((c-.65)*.55,0,.12)
        if name=="Road":
            yy,xx=np.indices((N,N))
            value += .035*np.sin(2*np.pi*xx/N*4)
        rgb=np.array(color)[None,None,:]*(1+value[:,:,None])
        rgb += (b-.5)[:,:,None]*np.array([12,5,-12])
        Image.fromarray(np.uint8(np.clip(rgb,0,255)),"RGB").save(target/(name+".png"))

def tree(kind, variant):
    """Paint depth-layered foliage clusters, branches and bark into a transparent card."""
    rng=np.random.default_rng(8100+kind*31+variant)
    im=Image.new("RGBA",(256,256)); d=ImageDraw.Draw(im)
    # Anchor is (128,224). Full trees include trunk and crown.
    if kind<3:
        trunk=[(118,225),(134,225),(131,151),(137,78),(125,75),(123,151)]
        d.polygon(trunk,fill=(83,65,43,255))
        d.line([(122,221),(126,156),(130,90)],fill=(130,100,65,255),width=4)
        for side in (-1,1):
            for j in range(3):
                y=150-j*24
                d.line([(128,y),(128+side*(35+j*6),y-38)],fill=(92,69,44,255),width=5-j)
    clusters=[]
    if kind==0:
        for i in range(88):
            a=rng.uniform(0,2*np.pi); r=np.sqrt(rng.random())
            clusters.append((128+np.cos(a)*r*79,105+np.sin(a)*r*65,rng.uniform(13,29),rng.uniform(10,24)))
        palette=(85,111,48)
    elif kind==1:
        for i in range(115):
            y=rng.uniform(39,194); width=12+(y-39)*.48
            clusters.append((128+rng.uniform(-width,width),y,rng.uniform(8,19),rng.uniform(7,15)))
        palette=(53,88,54)
    elif kind==2:
        for i in range(90):
            a=rng.uniform(0,2*np.pi); r=np.sqrt(rng.random())
            clusters.append((128+np.cos(a)*r*79,105+np.sin(a)*r*53,rng.uniform(11,24),rng.uniform(15,35)))
        for i in range(32):
            x=rng.uniform(52,204); y=rng.uniform(126,176)
            clusters.append((x,y,rng.uniform(6,11),rng.uniform(21,38)))
        palette=(96,121,52)
    elif kind==3:
        for i in range(65):
            clusters.append((128+rng.uniform(-82,82),rng.uniform(132,207),rng.uniform(12,27),rng.uniform(10,23)))
        palette=(87,108,49)
    else:
        for i in range(100):
            x=rng.uniform(53,203); y=rng.uniform(193,224); h=rng.uniform(27,100)
            dx=rng.uniform(-25,25); c=int(rng.uniform(72,129))
            d.polygon([(x-2,y),(x+dx,y-h),(x+3,y)],fill=(c,int(c*1.17),int(c*.49),255))
        return im
    # Back-to-front lobes, shaded with dozens of individually painted leaf groups.
    for x,y,rx,ry in sorted(clusters,key=lambda c:c[1]):
        shade=rng.uniform(.63,1.08)+(125-y)*.0018
        col=tuple(int(np.clip(k*shade,0,255)) for k in palette)
        d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=(*col,255))
        for j in range(32):
            a=rng.uniform(0,2*np.pi); r=np.sqrt(rng.random())
            px=x+np.cos(a)*r*rx*.91; py=y+np.sin(a)*r*ry*.91
            s=rng.uniform(1.7,4.7); v=rng.uniform(.82,1.3)+(y-py)*.006
            leaf=tuple(int(np.clip(k*v,0,255)) for k in col)
            d.ellipse((px-s,py-s*.7,px+s,py+s*.7),fill=(*leaf,255))
    return im

def foliage():
    atlas=Image.new("RGBA",(1024,2048))
    for k in range(5):
        for v in range(3):
            atlas.paste(tree(k,v),(v*256,k*256))
    atlas.save(ROOT/"AocClassicFoliageAtlas.png")

if __name__=="__main__":
    terrain()
    foliage()
