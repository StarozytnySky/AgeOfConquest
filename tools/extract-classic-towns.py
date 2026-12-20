"""Extract the four skirmish courts from original Celtic Kings scenario files."""
from pathlib import Path
from math import atan2
import runpy
import sys

ck = runpy.run_path(str(Path(__file__).with_name('prepare-ck-maps.py')))
scenarios = [('Battle for Stonehenge.BFHP',9),('Four kingdoms.BFHP',3),
             ('Four kingdoms.BFHP',1),('Four kingdoms.BFHP',5)]
services = ['barracks','blacksmith','tavern','arena','druidhouse','temple']
def extract(folder, file, site):
    meta, raw, root = ck['read_map'](folder/file)
    objects = [(o.get('class').lower(), int(o.get('x')), int(o.get('y')))
               for o in root.find(f".//settlement[@id='{site}']").findall('scriptobj')]
    hall, x0, y0 = next(o for o in objects if o[0].endswith('townhall'))
    entries = [(c,x-x0,y-y0) for c,x,y in objects if c != 'impassable' and c != hall]
    perimeter = sorted((o for o in entries if o[0][1:].startswith(('wall','gate','tower'))),
                       key=lambda o: atan2(o[2],o[1]))
    buildings = sorted((o for o in entries if o not in perimeter),
                       key=lambda o: next(i for i,s in enumerate(services) if o[0][1:].startswith(s)))
    assert len(buildings)==5
    grid = 'Terrain.terrain.grid'
    samples = list(ck['grid_samples'](raw[grid],grid,meta['width'],meta['height']))
    def inside(x,y):
        return sum((a>y)!=(b>y) and x < u+(v-u)*(y-a)/(b-a)
                   for (_,u,a),(_,v,b) in zip(perimeter,perimeter[1:]+perimeter[:1]))%2
    terrain = [(x-x0,y-y0,samples[(y//64)*(meta['width']//64)+x//64])
               for y in range((y0//64-20)*64+32,y0+1300,64)
               for x in range((x0//64-20)*64+32,x0+1300,64) if inside(x-x0,y-y0)]
    return buildings,perimeter,terrain

SCALE = 13
def project(x,y):
    return ((x-y)*SCALE,(-x-y)*SCALE)

def cell(x,y):
    return tuple((v+1000)//2000 for v in project(x,y))

def claims(p):
    # Trace the closed wall through cells and give each sample to its nearest panel.
    owners = {}
    for i,(_,x,y) in enumerate(p):
        j = (i+1)%len(p)
        _,u,v = p[j]
        for k in range(129):
            key = cell(x+(u-x)*k/128,y+(v-y)*k/128)
            owners[tuple(map(int,key))] = i if k<64 else j
    for i,(_,x,y) in enumerate(p):
        owners[cell(x,y)] = i
    return [[pt for pt,index in owners.items() if index==i] for i in range(len(p))]

def neighbors(x,z):
    return [(x+1,z),(x-1,z),(x,z+1),(x,z-1)]

def flood(blocked):
    queue = [(0,2)]
    seen = set(queue)
    for pt in queue:
        for x,z in neighbors(*pt):
            if (x,z) not in blocked and (x,z) not in seen and max(abs(x),abs(z))<=12:
                queue.append((x,z))
                seen.add((x,z))
    return seen

def compile_site(folder,file,site):
    buildings,p,terrain = extract(folder,file,site)
    walls = claims(p)
    gates = [i for i,(name,_,_) in enumerate(p) if name.startswith(('ggate','rwalll'))]
    assert len(gates)==4 and all(walls)
    occupied = set(sum(walls,[]))
    assert len(occupied)==sum(map(len,walls)) and all(max(abs(x),abs(z-2))<=11 for x,z in occupied)
    occupied.update((x,z) for x in range(-2,3) for z in range(-1,2))
    lanes = set()
    anchors = {cell(a,b) for _,a,b in buildings}
    for i in gates:
        blocked = (occupied | anchors) - set(walls[i])
        queue = [(0,2)]
        parent = {queue[0]:None}
        for pt in queue:
            if pt in walls[i]:
                while pt:
                    lanes.add(pt)
                    pt = parent[pt]
                break
            for nxt in neighbors(*pt):
                if nxt not in parent and nxt not in blocked and max(map(abs,nxt))<=11:
                    queue.append(nxt)
                    parent[nxt] = pt
    lots = []
    for i,(_,a,b) in enumerate(buildings):
        x,z = cell(a,b)
        assert (x,z) not in occupied
        radius = 2 if i in (0,3) else 1
        lot = sorted({(x+j,z+k) for j in range(-radius,radius+1) for k in range(-1,2)} - occupied - lanes)
        assert (x,z) in lot and len(lot)>=4, (site,i,lot)
        occupied.update(lot)
        lots.append(lot)
    court = flood(occupied)
    assert (0,2) not in occupied and (12,12) not in court
    for i in gates:
        assert (12,12) in flood(occupied-set(walls[i])), (site,i)
    assert set(sum((walls[i] for i in gates),[])) <= flood(occupied - set(sum((walls[i] for i in gates),[])))
    doors = []
    for lot in lots:
        candidates = {q for pt in lot for q in neighbors(*pt)} & court - set(doors) - {(0,2)}
        doors.append(min(candidates,key=lambda pt:(pt[0]**2+pt[1]**2,pt)))
    muster = min(([(x+j,z+k) for k in range(3) for j in range(3)] for x,z in court
                  if all((x+j,z+k) in court-set(doors)-{(0,2)} for j in range(3) for k in range(3))),
                 key=lambda pts:((pts[4][0]+4)**2+(pts[4][1]-1)**2,pts))
    roads = [(x,y,v) for x,y,v in terrain if v in (7,14)]
    assert len(roads)>100
    print(file,site,len(p),len(roads),doors,muster[0])
    return buildings+p,lots+walls,doors,muster,roads

def generate(folder):
    lines = ['// Generated by tools/extract-classic-towns.py from CK scenario coordinates.',
             'namespace Aoc.Simulation','{','    internal static class ClassicTownData','    {',
             f'        internal const int Scale = {SCALE};']
    for i,(file,site) in enumerate(scenarios):
        objects,lots,doors,muster,roads = compile_site(folder,file,site)
        assert muster == [(x,z) for z in range(3) for x in range(-5,-2)] and not set(muster)&set(doors)
        assert len(objects)<64 and all(v==(14 if i%2 else 7) for _,_,v in roads)
        lines += [f'        // {file}, settlement {site}',f'        internal static readonly ClassicTownPart[] Town{i} =','        {']
        for j,((name,x,y),lot) in enumerate(zip(objects,lots)):
            dx,dz = doors[j] if j<5 else (0,0)
            pairs = ', '.join(f'{u},{v}' for u,v in lot)
            lines.append(f'            new ClassicTownPart("{name}", {x}, {y}, {dx}, {dz}, {pairs}),')
        lines += ['        };',f'        internal static readonly short[] Road{i} =','        {']
        for start in range(0,len(roads),8):
            lines.append('            '+', '.join(f'{x},{y}' for x,y,_ in roads[start:start+8])+',')
        lines.append('        };')
    for i,(file,site) in enumerate([('Islands war.BFHP',19),('Battle for Stonehenge.BFHP',12)]):
        _,_,root = ck['read_map'](folder/file)
        group = root.find(f".//settlement[@id='{site}']")
        objects = [(o.get('class').lower(), int(o.get('x')), int(o.get('y'))) for o in group.findall('scriptobj')]
        _,cx,cy = next(o for o in objects if o[0].endswith('village'))
        houses = [(name,x-cx,y-cy) for name,x,y in objects if name[1:].startswith('house')]
        assert len(houses)==4
        lines += [f'        // {file}, settlement {site}',f'        internal static readonly ClassicTownPart[] Village{i} =','        {']
        occupied = {(x,z) for x in range(-1,2) for z in range(-3,0)}
        for name,x,y in houses:
            u,v = ((x-y)*12+1000)//2000, (-(x+y)*12+1000)//2000
            lot = {(a,b) for a in range(u-1,u+2) for b in range(v-3,v)}
            assert not lot & occupied and all(max(abs(a),abs(b))<=5 for a,b in lot)
            occupied.update(lot)
            lines.append(f'            new ClassicTownPart("{name}", {x}, {y}, 0, 0),')
        queue = [(0,0)]
        for pt in queue:
            queue.extend(q for q in neighbors(*pt) if q not in occupied and q not in queue and max(map(abs,q))<=5)
        assert (0,0) not in occupied and set(queue)>={(0,5),(5,0),(-5,0),(0,-5)}
        lines.append('        };')
    lines.append('        internal static readonly ClassicTownPart[][] Villages = { Village0, Village1 };')
    lines += ['        internal static readonly ClassicTownPart[][] Towns = { Town0, Town1, Town2, Town3 };',
              '        internal static readonly short[][] Roads = { Road0, Road1, Road2, Road3 };','    }','}']
    return '\n'.join(lines)+'\n'

if __name__=='__main__':
    target = Path(__file__).resolve().parents[1]/'Assets/Game/Simulation/ClassicTownData.cs'
    output = generate(Path(sys.argv[1]))
    if '--check' in sys.argv:
        if target.read_text()!=output:
            raise SystemExit('Town data differs from scenario files')
    else:
        target.write_bytes(output.encode())
