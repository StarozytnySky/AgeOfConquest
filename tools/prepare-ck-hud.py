#!/usr/bin/env python3
"""Export a local Celtic Kings HUD skin from the original assets.pak."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import struct
import sys
import tempfile

spec = importlib.util.spec_from_file_location("hud_ck", Path(__file__).with_name("import-ck-art.py"))
ck = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = ck
spec.loader.exec_module(ck)

PORTRAITS = {
    "gswordsman":"GSWORDSMAN", "garcher":"GARCHER", "gaxeman":"GAXEMAN",
    "gspearman":"GSPEARMAN", "ghorseman":"GHORSEMAN", "gwfighter":"WOMANWARRIOR",
    "gvikinglord":"VIKING LORD", "gdruid":"GDRUID", "rhastatus":"RSWORDSMAN",
    "rarcher":"RARCHER", "rgladiator":"GLADIATOR", "rprinciple":"RSPEARMAN",
    "rscout":"RHORSEMAN", "rpraetorian":"RPRAETORIAN", "rliberatus":"LIBERATUS",
    "rpriest":"PRIEST", "gaul-hero":"GHERO1", "rome-hero":"RHERO8",
    "wagon":"WAGON", "multi":"MULTI", "gaul-city":"GTOWNHALL", "rome-city":"RTOWNHALL",
    "gaul-fortress":"GTOWNHALL", "rome-fortress":"RTOWNHALL",
    "gaul-village":"GHOUSE", "rome-village":"RHOUSE",
    "teutonarcher":"TEUTONARCHER", "teutonmetal":"TEUTONMETAL", "teutonwolf":"TEUTONWOLF",
    "gaul-barracks":"GBARRACKS", "rome-barracks":"RBARRACKS",
    "gaul-blacksmith":"GBLACKSMITH", "rome-blacksmith":"RBLACKSMITH",
    "gaul-tavern":"GTAVERN", "rome-tavern":"RTAVERN",
    "gaul-arena":"GARENA", "rome-arena":"RARENA",
    "gaul-religion":"GDRUIDHOUSE", "rome-religion":"RTEMPLE",
    "gaul-wall":"GWALLS", "rome-wall":"RWALLS",
    "gaul-gate":"GGATES", "rome-gate":"RGATES",
    "gaul-tower":"GTOWER", "rome-tower":"RTOWER", "catapult":"CATAPULT",
}
COMMANDS = {
    "gswordsman":"TRAIN GSWORDSMAN", "garcher":"TRAIN GARCHER", "gaxeman":"TRAIN GAXEMAN",
    "gspearman":"TRAIN GSPEARMAN", "ghorseman":"TRAIN GHORSEMAN", "gwfighter":"TRAIN WW",
    "gdruid":"TRAIN DRUID", "rhastatus":"TRAIN RHASTATI", "rarcher":"TRAIN RARCHER",
    "rgladiator":"TRAIN RGLADIATOR", "rprinciple":"TRAIN RPRINCIPLE", "rscout":"TRAIN RSCOUT",
    "rpraetorian":"TRAIN RPRAETORIAN", "rpriest":"TRAIN PRIEST", "gaul-hero":"HIRE HERO",
    "rome-hero":"HIRE RHERO", "wagon":"CREATE MULE", "load-food":"LOAD FOOD", "load-gold":"LOAD GOLD",
    "move":"MOVE", "attack":"ATTACK", "patrol":"PATROL", "stand-ground":"STAND GROUND",
    "heal":"HEAL", "mass-healing":"MASS HEALING", "mist":"MIST", "possess":"POSSESS",
    "sacrifice":"SACRIFICE", "open-gate":"OPEN GATE", "close-gate":"CLOSE GATE",
    "capture":"CAPTURE", "repair":"REPAIR",
    "add-population":"ADD POPULATION", "buy-food":"BUY FOOD", "invest":"INVEST",
    "take-loan":"GET LOAN", "repay-loan":"REPAY LOAN", "cancel":"CANCEL",
    "catapult-attack":"CATAPULT ATTACK", "desert-catapult":"DESERT CATAPULT",
    "wind-of-wisdom":"WISE WIND", "starvation":"HUNGER", "golden-rain":"GOLD RAIN",
    "death-wish":"LAST SACRIFICE", "teuton-uprising":"T INVASION",
}
HERO_COMMANDS = {
    "attach": ("SPECIALS", "ATTACH"), "detach": ("SPECIALS", "LEAVE ARMY"),
    "form-block": ("STATES", "BLOCK FORM"), "form-line": ("STATES", "LINE FORM"),
    "form-horse-wings": ("STATES", "HORSE WING FORM"), "form-ranged-wings": ("STATES", "RANGED WINGS FORM"),
}
STATS = {"health":"HEART ICO", "food":"FOOD ICO", "gold":"GOLD ICO",
         "population":"POP ICO", "level":"LEVEL ICO", "army":"ARMY ICO"}

def decode_bmp(data, key=None):
    """Decode bounded uncompressed RGB555/BGR24 BMPs with exact optional color key."""
    ck.require(len(data) >= 54 and data[:2] == b"BM", "Invalid BMP")
    offset = struct.unpack_from("<I", data, 10)[0]
    header, w, signed_h, planes, bits, compression = struct.unpack_from("<IiiHHI", data, 14)
    h = abs(signed_h)
    ck.require(header == 40 and 0 < w <= 1600 and 0 < h <= 160 and
               planes == 1 and bits in (16,24) and compression == 0 and offset >= 54,
               "Unsupported HUD BMP layout")
    stride = ((w * bits + 31) // 32) * 4
    ck.require(offset + stride * h <= len(data), "Truncated HUD BMP")
    out = bytearray(w*h*4)
    for y in range(h):
        row = offset + (h-1-y if signed_h > 0 else y)*stride
        for x in range(w):
            i = row + x*(bits//8)
            rgb = ck.rgb555(struct.unpack_from("<H",data,i)[0]) if bits == 16 else tuple(data[i:i+3][::-1])
            alpha = 0 if rgb == key else 255
            out[(y*w+x)*4:(y*w+x+1)*4] = bytes((*rgb,alpha))
    return w,h,bytes(out)

def decode_cursor(raw):
    """Decode the standalone indexed 32px CUR sources; reject destination-dependent XOR pixels."""
    ck.require(len(raw) >= 62 and struct.unpack_from("<HHH", raw) == (0, 2, 1), "Unsupported CUR directory")
    w, h, _, _, hx, hy, size, offset = struct.unpack_from("<BBBBHHII", raw, 6)
    ck.require((w, h) == (32, 32) and hx < w and hy < h and offset >= 22 and size == 40 + 1024 + 1024 + 128 and offset + size == len(raw), "Invalid cursor bounds")
    data = raw[offset:]
    header, dw, dh, planes, bits, compression, _, _, _, colors, _ = struct.unpack_from("<IiiHHIIiiII", data)
    ck.require((header, dw, dh, planes, bits, compression, colors) == (40, 32, 64, 1, 8, 0, 256)
               and len(data) == 40 + 1024 + 1024 + 128, "Unsupported cursor DIB")
    palette = [tuple(data[i:i+3][::-1]) for i in range(40, 1064, 4)]
    pixels = bytearray(w*h*4)
    for y in range(h):
        sy = h-1-y
        for x in range(w):
            index = data[1064 + sy*w + x]
            transparent = data[2088 + sy*4 + x//8] & (128 >> (x%8))
            ck.require(not transparent or palette[index] == (0,0,0), "Destination-dependent cursor XOR")
            at = (y*w+x)*4
            pixels[at:at+4] = bytes((*palette[index],0 if transparent else 255))
    return w, h, bytes(pixels), (hx, hy)


def crop(w,h,pixels,x,y,cw,ch):
    """Copy one state from a horizontal strip without sampling adjacent states."""
    ck.require(0 <= x <= w-cw and 0 <= y <= h-ch and cw > 0 and ch > 0, "Invalid crop")
    return b"".join(pixels[((y+r)*w+x)*4:((y+r)*w+x+cw)*4] for r in range(ch))

def export(source, output):
    """Publish a complete manifest only after every selected image was converted."""
    ck.require(not output.exists(), "Output directory already exists")
    pack = ck.Pack(source / "assets.pak")
    output.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".ck-hud-",dir=output.parent) as temp:
        stage=Path(temp)/"hud"; stage.mkdir()
        entries=[]
        missing=[]
        def write(id, path, w,h,pixels,source_hash,state=-1):
            png=ck.png_bytes(w,h,pixels)
            (stage/(id+".png")).write_bytes(png)
            entries.append(dict(id=id,width=w,height=h,sha256=hashlib.sha256(png).hexdigest(),
                                source=path,sourceSha256=source_hash,state=state))
        def single(id,path,key=None):
            data=pack.read(path)
            w,h,px=decode_bmp(data,key)
            write(id,path,w,h,px,hashlib.sha256(data).hexdigest())
        def strip(id,path):
            data=pack.read(path)
            w,h,px=decode_bmp(data,(0,255,0))
            ck.require((w,h)==(153,51),"Unexpected command strip")
            digest=hashlib.sha256(data).hexdigest()
            for state in range(3):
                write(id+"-"+str(state),path,51,51,crop(w,h,px,state*51,0,51,51),digest,state)
        for nation,cmd in (("gaul","CMDBAR"),("rome","CMDBARROME")):
            single(nation+"-top",f"INTERFACE\\INFOBAR\\{nation.upper()}\\BACKEMPTY.BMP")
            single(nation+"-selected-top",f"INTERFACE\\INFOBAR\\{nation.upper()}\\BACK.BMP")
            single(nation+"-health",f"INTERFACE\\INFOBAR\\{nation.upper()}\\HEALTH.BMP",(0,255,0))
            single(nation+"-bottom",f"INTERFACE\\{cmd}\\CMDBAR.BMP")
            single(nation+"-frame",f"INTERFACE\\INFOBAR\\{nation.upper()}\\FRAMEWONMB.BMP",(0,255,0))
            single(nation+"-item-frame",f"INTERFACE\\INFOBAR\\{nation.upper()}\\H_ITEMS.BMP",(0,255,0))
            single(nation+"-item-glow",f"INTERFACE\\INFOBAR\\{nation.upper()}\\H_ITEMSGLOW.BMP",(0,255,0))
            strip(nation+"-map",f"INTERFACE\\{cmd}\\EMPTYMENU\\MINIMAP.BMP")
            for id,filename in COMMANDS.items():
                path=f"INTERFACE\\{cmd}\\ACTIONS\\{filename}.BMP"
                if path in pack.entries:
                    strip(nation+"-cmd-"+id,path)
                else:
                    missing.append(dict(id=nation+"-cmd-"+id,source=path))
            for id,(directory,filename) in {**HERO_COMMANDS, "stop-selling-food": ("STATES", "STOP SELLING FOOD")}.items():
                path=f"INTERFACE\\{cmd}\\{directory}\\{filename}.BMP"
                if path in pack.entries:
                    strip(nation+"-cmd-"+id,path)
                else:
                    missing.append(dict(id=nation+"-cmd-"+id,source=path))
        # These standalone files are not proof of the executable IDC_* resource mapping.
        for id, path in (("cursor-arow", r"CURSORS\AROW.CUR"), ("cursor-sward", r"CURSORS\SWARD.CUR")):
            raw = pack.read(path)
            w,h,px,hotspot = decode_cursor(raw)
            write(id,path,w,h,px,hashlib.sha256(raw).hexdigest())
            entries[-1]["hotspot"] = list(hotspot)
        single("health-gradient","INTERFACE\\INFOBAR\\HEALTH GRADIENT 2.BMP")
        for id,filename in PORTRAITS.items():
            single("portrait-"+id,f"INTERFACE\\ICONS\\{filename}.BMP",(0,255,0))
        for id,filename in STATS.items():
            single("stat-"+id,f"INTERFACE\\INFOBAR\\COMMON\\{filename}.BMP",(0,0,0))
        ck.require(len(entries) <= 400 and len({e["id"] for e in entries}) == len(entries), "Invalid HUD pack")
        (stage/"hud.json").write_text(json.dumps(dict(schema=1,entries=entries,missing=missing),separators=(",",":")),encoding="utf-8")
        stage.rename(output)
    return entries

if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,required=True)
    parser.add_argument("--output",type=Path,required=True)
    args=parser.parse_args()
    print(f"Exported {len(export(args.source,args.output))} local HUD textures.")
