"""Build six original settlement cards for CK-09 (Pillow, authoring only).

The reference manual describes existing Roman/Gaul settlement infrastructure.
This is an independently drawn 45-degree projection, not extracted game art.
Coordinates are local to the painted footprint; no simulation data is changed.
"""
from pathlib import Path
try:
    from PIL import Image, ImageDraw
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None
import math
import random

CELL, SS = 512, 2

def settlement(nation, kind):
    rng = random.Random(8273 + nation * 31 + kind)
    im = Image.new("RGBA", (CELL * SS, CELL * SS))
    d = ImageDraw.Draw(im)
    roman = nation == 1

    def project(x, z, y=0):
        return ((256 + (x-z)*108)*SS, (298+(x+z)*75-y*126)*SS)

    def polygon(points, color, outline=None):
        d.polygon([project(*pt) for pt in points], fill=color, outline=outline)

    def line(points, color, width=1):
        d.line([project(*pt) for pt in points], fill=color, width=max(1, round(width*SS)))

    def shade(c, scale):
        return tuple(max(0, min(255, round(v*scale))) for v in c[:3])+(255,)

    def box(x,z,w,h,top, wall, roof, base=0):
        x1,z1=x+w,z+h
        y=base+top
        edge=(60,49,37,255)
        polygon([(x1,z,base),(x1,z1,base),(x1,z1,y),(x1,z,y)],shade(wall,.72),edge)
        polygon([(x,z1,base),(x1,z1,base),(x1,z1,y),(x,z1,y)],wall,edge)
        polygon([(x,z,y),(x1,z,y),(x1,z1,y),(x,z1,y)],roof,edge)
        return y

    def masonry(x,z,w,h,top,base=0):
        stone=(166,153,121,255)
        y=box(x,z,w,h,top,stone,(187,175,147,255),base)
        for side in range(2):
            for row in range(max(1, int(top/.066))):
                yy=base+(row+1)*top/(max(1,int(top/.066))+1)
                if side==0:
                    line([(x,z+h,yy),(x+w,z+h,yy)],(116,105,82,255),.75)
                    for n in range(1, max(2,round(w/.075))):
                        xx=x+(n-.45*(row%2))*w/max(2,round(w/.075))
                        line([(xx,z+h,yy),(xx,z+h,yy-top/(max(1,int(top/.066))+1))],(121,111,90,255),.6)
                else:
                    line([(x+w,z,yy),(x+w,z+h,yy)],(89,83,66,255),.75)
        return y

    def roman_house(x,z,w,h,wall_height=.22, temple=False):
        y=masonry(x,z,w,h,wall_height)
        ridge=y+.16
        roof=(156,80,48,255)
        edge=(75,47,29,255)
        # Gabled roof with actual visible tiled planes.
        polygon([(x-.025,z-.025,y),(x+w+.025,z-.025,y),(x+w+.025,z+h/2,ridge),(x-.025,z+h/2,ridge)],shade(roof,1.14),edge)
        polygon([(x-.025,z+h/2,ridge),(x+w+.025,z+h/2,ridge),(x+w+.025,z+h+.025,y),(x-.025,z+h+.025,y)],roof,edge)
        polygon([(x+w+.025,z-.025,y),(x+w+.025,z+h+.025,y),(x+w+.025,z+h/2,ridge)],shade(roof,.70),edge)
        for n in range(1,max(4,round(w/.035))):
            xx=x+n*w/max(4,round(w/.035))
            line([(xx,z+h/2,ridge),(xx,z+h+.025,y)],(111,55,33,255),.65)
            line([(xx+.005,z+h/2,ridge),(xx+.005,z+h+.025,y)],(190,107,61,255),.55)
        for k in range(1,5):
            q=k/5
            line([(x,z+h/2+h/2*q,ridge+(y-ridge)*q),(x+w,z+h/2+h/2*q,ridge+(y-ridge)*q)],(115,59,39,255),.55)
        doorw=min(w*.24,.12)
        polygon([(x+w*.5-doorw/2,z+h,0),(x+w*.5+doorw/2,z+h,0),(x+w*.5+doorw/2,z+h,y*.65),(x+w*.5-doorw/2,z+h,y*.65)],(72,49,29,255))
        if temple:
            for n in range(4):
                xx=x+.035+n*(w-.07)/3
                box(xx-.018,z+h+.008,.035,.035,y*.90,(207,195,160,255),(223,214,185,255))
        else:
            for q in (.19,.81):
                xx=x+w*q
                polygon([(xx-.023,z+h,y*.47),(xx+.023,z+h,y*.47),(xx+.023,z+h,y*.72),(xx-.023,z+h,y*.72)],(58,47,30,255))

    def gaul_hut(x,z,r, tall=False):
        n=14
        wall=(139,110,66,255)
        y=.20 if tall else .15
        roof_y=y+(.29 if tall else .22)
        pts=[(x+r*math.cos(2*math.pi*i/n),z+r*math.sin(2*math.pi*i/n)) for i in range(n)]
        for i in sorted(range(n),key=lambda i: sum(pts[i])+sum(pts[(i+1)%n])):
            a,b=pts[i],pts[(i+1)%n]
            polygon([(*a,0),(*b,0),(*b,y),(*a,y)],shade(wall,.72+.26*(1+math.sin(2*math.pi*i/n))/2),(75,56,33,255))
            for j in (.25,.72):
                xx=a[0]+(b[0]-a[0])*j; zz=a[1]+(b[1]-a[1])*j
                line([(xx,zz,0),(xx,zz,y)],(86,59,34,255),.8)
        roof=(173,139,73,255)
        pts=[(x+(a-x)*1.15,z+(b-z)*1.15) for a,b in pts]
        for i in sorted(range(n),key=lambda i: sum(pts[i])+sum(pts[(i+1)%n])):
            a,b=pts[i],pts[(i+1)%n]
            col=shade(roof,.78+.35*(1+math.sin(2*math.pi*i/n))/2)
            polygon([(*a,y),(*b,y),(x,z,roof_y)],col,(106,78,40,255))
            for j in range(1,8):
                t=j/8
                xx=a[0]+(b[0]-a[0])*t; zz=a[1]+(b[1]-a[1])*t
                line([(xx,zz,y+.012),(x+(xx-x)*.16,z+(zz-z)*.16,roof_y-.04)],shade(col,.82+rng.random()*.22),.7)
            for q in (.28,.55,.78):
                line([(x+(a[0]-x)*q,z+(a[1]-z)*q,roof_y+(y-roof_y)*q),
                      (x+(b[0]-x)*q,z+(b[1]-z)*q,roof_y+(y-roof_y)*q)],shade(col,.83),.65)
        # Small visible door on the forward side.
        xx=x+r*.68; zz=z+r*.68
        polygon([(xx-.055,zz+.04,0),(xx+.04,zz-.025,0),(xx+.04,zz-.025,y*.75),(xx-.055,zz+.04,y*.75)],(59,42,26,255))

    def palisade(x,z,w,h):
        # A series of upright sharpened logs rather than a flat rectangular wall.
        count=max(1,round(max(w,h)/.055))
        for i in range(count):
            t=(i+.5)/count
            xx=x+w*t; zz=z+h*t
            r=.026
            col=(116+rng.randrange(-12,13),82,44,255)
            polygon([(xx-r,zz,0),(xx+r,zz,0),(xx+r,zz,.25),(xx,zz,.33),(xx-r,zz,.25)],col,(69,48,26,255))
            line([(xx-r*.45,zz,.025),(xx-r*.45,zz,.24)],(158,112,57,255),.75)

    def wall(x,z,w,h):
        y=masonry(x,z,w,h,.28)
        n=max(1,round(max(w,h)/.12))
        for i in range(n):
            t=i/n
            xx=x+w*t; zz=z+h*t
            box(xx,zz,min(w/n*.6+.02,w),min(h/n*.6+.02,h),.075,(166,151,121,255),(194,179,147,255),y)

    # Irregular packed-earth footprint and subtle hand-painted stones.
    edge=[(-.88,-.85),(-.48,-.93),(.18,-.9),(.86,-.84),(.94,-.17),(.9,.48),(.82,.9),(.05,.94),(-.62,.88),(-.92,.55),(-.94,-.15)]
    polygon([(x,z,0) for x,z in edge],(123,111,77,255))
    for _ in range(420):
        x,z=rng.uniform(-.84,.84),rng.uniform(-.84,.84)
        c=rng.choice([(116,105,72,255),(139,124,84,255),(150,137,94,255),(102,100,64,255)])
        line([(x,z,.002),(x+rng.uniform(.005,.035),z+rng.uniform(.005,.025),.002)],c,.65)
    # Roads within the settlement are painted only, not navigational objects.
    polygon([(-.10,-.85,0),(.09,-.85,0),(.09,.88,0),(-.10,.88,0)],(157,138,94,255))
    polygon([(-.85,-.08,0),(.85,-.08,0),(.85,.08,0),(-.85,.08,0)],(151,133,91,255))

    fortified=kind!=0
    if fortified:
        if roman:
            wall(-.88,-.88,1.76,.075); wall(-.88,-.88,.075,1.76)
        else:
            palisade(-.88,-.88,1.76,0); palisade(-.88,-.88,0,1.76)

    # Buildings laid out by forward depth. Larger sites display a central civic building.
    sites=[(-.52,-.49),(.35,-.48),(-.50,.39),(.35,.38)]
    if kind==0: sites=sites[:3]
    if kind==2: sites += [(-.30,-.10),(.30,.02)]
    for x,z in sorted(sites,key=lambda a:sum(a)):
        if roman:
            roman_house(x-.14,z-.13,.30,.29,.19)
        else:
            gaul_hut(x,z,.19,False)
    if kind!=0:
        if roman:
            roman_house(-.28,-.35,.56,.45,.32,temple=True)
        else:
            gaul_hut(-.06,-.22,.30,True)
    # Fortification front sides leave a recognizable gate opening.
    if fortified:
        if roman:
            wall(-.88,.79,.69,.085); wall(.19,.79,.69,.085); wall(.79,-.88,.085,1.76)
            for x,z in [(-.94,.72),(.72,.72),(.72,-.94)]:
                y=masonry(x,z,.23,.23,.43)
                for a,b in [(0,0),(.17,0),(0,.17),(.17,.17)]:
                    box(x+a,z+b,.06,.06,.08,(172,159,130,255),(202,187,154,255),y)
        else:
            palisade(-.88,.83,.68,0); palisade(.20,.83,.68,0); palisade(.83,-.88,0,1.76)
            for x,z in [(-.83,.72),(.72,.72)]:
                y=box(x,z,.16,.16,.43,(126,89,44,255),(154,113,61,255))
                box(x-.035,z-.035,.23,.23,.07,(103,73,40,255),(176,139,75,255),y)
    # Faction cloth mask, not a civilization identifier. The runtime changes its color on capture.
    fx,fz=.16,.66
    line([(fx,fz,0),(fx,fz,.54)],(83,57,32,255),2)
    polygon([(fx,fz,.52),(fx+.22,fz,.47),(fx+.22,fz,.31),(fx,fz,.36)],(206,27,178,255),(81,41,62,255))
    line([(fx+.025,fz,.49),(fx+.19,fz,.45)],(218,175,94,255),1)
    return im.resize((CELL,CELL),Image.Resampling.LANCZOS)

def main():
    atlas=Image.new("RGBA",(2048,1024))
    for nation in range(2):
        for kind in range(3):
            atlas.paste(settlement(nation,kind),(kind*CELL,nation*CELL))
    target=Path(__file__).resolve().parents[1]/"Assets/Game/Prototype/Resources/AocClassicSettlements.png"
    atlas.save(target,optimize=True)

if __name__=="__main__":
    main()
