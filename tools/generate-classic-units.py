"""Generate the original CK-style prototype unit atlas (authoring only; Pillow required).
Eight screen directions, two nations, five prototype kinds per nation, eight sampled poses per direction.
No original game artwork is read. Coordinates are normalized to 64 units and exported into 96-pixel cells.
"""
from pathlib import Path
try:
    from PIL import Image, ImageDraw
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None
import math

CELL = 96
SS = 4

def frame(nation, kind, direction, pose):
    im = Image.new("RGBA", (64*SS, 64*SS))
    d = ImageDraw.Draw(im)
    def poly(points, fill, outline=None):
        d.polygon([(round(x*SS),round(y*SS)) for x,y in points],fill=fill,outline=outline,width=SS if outline else 1)
    def line(points, fill, width=1):
        d.line([(round(x*SS),round(y*SS)) for x,y in points],fill=fill,width=max(1,round(width*SS)),joint="curve")
    def oval(box, fill, outline=None):
        d.ellipse(tuple(round(x*SS) for x in box),fill=fill,outline=outline,width=SS if outline else 1)
    a = direction*math.pi/4
    dx,dy = math.sin(a),-math.cos(a)
    side = math.cos(a)
    gait = math.sin((pose-2)*math.pi/2)*4 if 2<=pose<=5 else 0
    swing = (5 if pose==6 else 12 if pose==7 else 0)
    bob = -abs(gait)*.22 - (.65 if pose == 1 else 0) - (.4 if pose == 4 else 0)
    lead = 1 if pose == 4 else -1 if pose == 2 else 0
    # Ground anchor at (32,56); keep all directions in the cell.
    x,y=32,39+bob
    roman = nation == 1
    dark=(43,36,29,255); leather=(109,75,47,255)
    metal=(172,172,153,255); hi=(229,221,192,255)
    cloth=(210,28,185,255); clothDark=(125,17,110,255)
    tunic=(146,112,77,255) if roman else (105,116,79,255)
    bronze=(164,125,66,255); trim=(217,184,105,255)
    skin=(188,137,91,255)
    if kind==3:
        # Cavalry silhouette: horse with four independently posed legs.
        hx=32+dx*4
        for sign in (-1,1):
            for front in (-1,1):
                bx=hx+front*8+sign*2
                line([(bx,43),(bx+front*2+gait*sign,50),(bx+gait*sign,55-(1.4 if lead==sign else 0))],dark,2.4)
        oval((hx-14,32,hx+14,47),(111,75,45,255),dark)
        oval((hx-11,33,hx+11,40),(152,106,65,255))
        poly([(hx+dx*8,37),(hx+dx*17-3,24),(hx+dx*17+3,28),(hx+dx*14,40)],leather,dark)
        oval((hx+dx*17-4,24,hx+dx*17+4,32),leather,dark)
        line([(hx-dx*13,36),(hx-dx*18,45)],dark,2.5)
        y=29+bob
    else:
        for sign in (-1,1):
            bx=x+sign*4
            lift = 1.5 if lead==sign else 0
            line([(bx,y+3),(bx+sign*1+dx*gait*sign,y+10),(bx+dx*gait*sign,y+16+dy*gait*.35-lift)],dark,4.2)
            line([(bx+dx*gait*sign,y+16+dy*gait*.35-lift),(bx+dx*gait*sign+dx*3,y+17+dy*gait*.35-lift)],leather,3)
    # Torso, belt, shoulder armor, head and directional equipment.
    poly([(x-7,y-14),(x+6,y-14),(x+8,y+1),(x+5,y+5),(x-6,y+5),(x-8,y)],tunic,dark)
    poly([(x-5,y-13),(x+5,y-13),(x+5,y-2),(x-5,y-2)],metal if roman else tunic)
    if roman:
        for band in range(4):
            yy=y-12+band*2.7
            line([(x-5,yy),(x+5,yy+.4)],(87,84,71,255),.8)
            line([(x-4,yy+.9),(x+4,yy+1.3)],hi,.55)
        poly([(x-5,y-1),(x+5,y-1),(x+6,y+5),(x-6,y+5)],clothDark)
        for k in range(-4,6,2): line([(x+k,y),(x+k,y+4)],cloth,1)
    else:
        for k in range(-4,6,3): line([(x+k,y-12),(x+k-1,y-2)],(67,78,52,255),.7)
        for k in range(3): line([(x-4,y-10+k*3),(x+4,y-10+k*3)],(157,133,91,255),.65)
        poly([(x-6,y-12),(x-2,y-14),(x+3,y-3),(x+1,y+1)],clothDark)
        line([(x-5,y-11),(x+2,y-1)],cloth,1.3)
    line([(x-6,y+1),(x+6,y+1)],leather,2)
    oval((x-8,y-15,x-2,y-9),metal,dark); oval((x+2,y-15,x+8,y-9),metal,dark)
    oval((x-5,y-22,x+5,y-12),skin,dark)
    # Distinct helmets and faces; front-facing heads reveal facial shading.
    helmet=bronze if roman else metal
    oval((x-5,y-24,x+5,y-17),helmet,dark)
    line([(x-4,y-21),(x+1,y-23),(x+4,y-21)],hi,.8)
    if roman:
        line([(x-5,y-19),(x-6,y-14)],helmet,1.6)
        line([(x+5,y-19),(x+6,y-14)],helmet,1.6)
        line([(x-5,y-18),(x+5,y-18)],trim,1)
    else:
        line([(x-4,y-19),(x-5,y-15)],leather,1.5)
        line([(x+4,y-19),(x+5,y-15)],leather,1.5)
        if dy>0:
            line([(x-2,y-15),(x,y-13),(x+2,y-15)],(91,60,35,255),1.2)
    if dy>0:
        line([(x-2,y-17),(x-1,y-17)],dark,.7)
        line([(x+1,y-17),(x+2,y-17)],dark,.7)
    if kind==4:
        poly([(x-6,y-14),(x+4,y-14),(x+9,y+8),(x-8,y+7)],clothDark,dark)
        line([(x-6,y-13),(x-7,y+6)],trim,1.3)
        line([(x,y-24),(x+1,y-29),(x+5,y-26)],cloth,3)
    elif roman and kind==0:
        line([(x-3,y-24),(x,y-26),(x+3,y-24)],clothDark,1.8)
    # Equipment is differentiated by archetype and screen direction.
    wx=x+dx*(10+swing*.5)+side*7
    wy=y-6+dy*(7+swing*.4)
    line([(x+side*5,y-10),(wx,wy)],skin,3)
    if kind==1:
        tx=max(5,min(59,wx+dx*14)); ty=max(7,min(53,wy+dy*12-13))
        line([(max(3,min(61,wx-dx*8)),max(3,min(60,wy-dy*8+8))),(tx,ty)],leather,2)
        poly([(tx-2,ty),(tx,ty-5),(tx+2,ty)],hi,dark)
    elif kind==2:
        pts=[(wx+math.sin(j*math.pi/8)*5,wy-10+j*2.5) for j in range(9)]
        line(pts,leather,2); line([pts[0],pts[-1]],hi,1)
    else:
        ex=wx+dx*6; ey=wy-12+dy*6
        line([(wx,wy),(ex,ey)],metal,3); line([(ex,ey),(ex+.8,ey-2)],hi,1)
        line([(wx-3,wy),(wx+3,wy)],leather,2)
    if kind!=2:
        sx=x-side*7-dx*3; sy=y-6-dy*3
        if roman:
            poly([(sx-5,sy-7),(sx+4,sy-7),(sx+5,sy+6),(sx+1,sy+8),(sx-4,sy+6)],dark)
            poly([(sx-4,sy-6),(sx+3,sy-6),(sx+4,sy+5),(sx+1,sy+7),(sx-3,sy+5)],cloth)
            for sign in (-1,1):
                line([(sx,sy),(sx+sign*3,sy-4),(sx+sign*2,sy-5)],trim,.8)
                line([(sx,sy),(sx+sign*3,sy+4),(sx+sign*2,sy+5)],trim,.8)
        else:
            oval((sx-5.8,sy-7,sx+5.8,sy+7),dark)
            oval((sx-4.8,sy-6,sx+4.8,sy+6),cloth)
            line([(sx-3,sy-4),(sx+3,sy+4)],trim,1)
            line([(sx+3,sy-4),(sx-3,sy+4)],trim,1)
        oval((sx-1.6,sy-1.6,sx+1.6,sy+1.6),metal)
    return im.resize((CELL,CELL),Image.Resampling.LANCZOS)

def main():
    atlas=Image.new("RGBA",(2048,4096))
    for nation in range(2):
        for k in range(5):
            for pose in range(8):
                for direction in range(8):
                    atlas.paste(frame(nation,k,direction,pose),((nation*8+direction)*CELL,(k*8+pose)*CELL))
    target=Path(__file__).resolve().parents[1]/"Assets/Game/Prototype/Resources/AocClassicUnits.png"
    atlas.save(target,optimize=True)
if __name__=="__main__":
    main()
