using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace Aoc.Simulation
{
    /// <summary>Portable, project-owned fixed map layout; no random map generation or source-game assets.</summary>
    [Serializable]
    public sealed class AuthoredMapDefinition
    {
        public int schema, size;
        public string id, name, description, season;
        public string[] layout, nations;
    }

    /// <summary>Validates an immutable authored layout and adapts it to the existing simulation's world envelope.</summary>
    public sealed class AuthoredMapRecipe
    {
        public const int Tiles = 16;
        public const int Schema = 1;
        private const int PassStep = 16;
        private readonly string[] rows, nations;
        private readonly Position[] starts;
        private readonly XElement objects = new XElement("mapobject");
        private readonly List<(int x,int y,int radius)> footprints = new List<(int,int,int)>();
        private readonly Dictionary<int,int[]> access = new Dictionary<int,int[]>();
        private int nextObject, nextSite;
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public string Season { get; }
        public int Size { get; }
        public int PlayerCount => nations.Length;
        public int ObjectCount => nextObject;
        public int SettlementCount => nextSite;
        private int TileSpan => Size / Tiles;

        public AuthoredMapRecipe(AuthoredMapDefinition definition)
        {
            if (definition == null || definition.schema != Schema ||
                !ValidId(definition.id) || !ValidName(definition.name) ||
                definition.description == null || definition.description.Length > 1024 ||
                !NativeMatchPlan.TryReadSeason(definition.season,out _) ||
                (definition.size != 8192 && definition.size != 12288 && definition.size != 16384) ||
                definition.layout == null || definition.layout.Length != Tiles ||
                definition.nations == null || definition.nations.Length < 2 || definition.nations.Length > 8)
                throw new InvalidDataException("Invalid authored map header.");
            Id=definition.id; Name=definition.name; Description=definition.description;
            Season=definition.season; Size=definition.size;
            rows=(string[])definition.layout.Clone(); nations=(string[])definition.nations.Clone();
            starts=new Position[nations.Length];
            foreach (string nation in nations)
                if (nation!="Gaul" && nation!="Roman") throw new InvalidDataException("Invalid starting civilization.");
            var found=new bool[PlayerCount];
            var required=new List<int>();
            int neutral=0;
            for (int y=0;y<Tiles;y++)
            {
                if (rows[y]==null || rows[y].Length!=Tiles) throw new InvalidDataException("Expected 16 characters in every layout row.");
                for (int x=0;x<Tiles;x++)
                {
                    char tile=rows[y][x];
                    if (tile>='A' && tile<='H')
                    {
                        int slot=tile-'A';
                        if (slot>=PlayerCount || found[slot]) throw new InvalidDataException("Duplicate or unspecified player start.");
                        found[slot]=true;
                        starts[slot]=Center(x,y);
                        required.Add(y*Tiles+x);
                    }
                    else if (tile=='v' || tile=='o') { neutral++; required.Add(y*Tiles+x); }
                    else if (".:#~=dwt".IndexOf(tile)<0) throw new InvalidDataException("Unknown layout symbol: "+tile);
                }
            }
            foreach (bool present in found) if (!present) throw new InvalidDataException("Missing player start.");
            if (neutral==0) throw new InvalidDataException("A strategic map needs at least one neutral economic site.");
            ValidateConnections(required);
            for (int slot=0;slot<PlayerCount;slot++) CreateHome(slot,starts[slot]);
            for (int y=0;y<Tiles;y++) for (int x=0;x<Tiles;x++)
            {
                char tile=rows[y][x];
                Position center=Center(x,y);
                if (tile=='v' || tile=='o')
                {
                    bool roman=(x+y)%2==0;
                    string cls=(roman?"R":"G")+(tile=='v'?"Village":"Outpost");
                    XElement settlement=CreateSettlement(cls,16,tile=='v'?80:0,tile=='v'?250:100,tile=='v'?500:250);
                    AddBuilding(settlement,cls,center.X,center.Z,16,56);
                    if (tile=='v')
                    {
                        AddObject(settlement,roman?"Rhouse03":"GHouse1",center.X-125,center.Z+95,16);
                        AddObject(settlement,roman?"Rhouse05":"GHouse2",center.X+125,center.Z+95,16);
                    }
                }
                else if (tile=='d' || tile=='w' || tile=='t')
                    AddObject(objects,tile=='d'?"Deer":tile=='w'?"Wolf":"TTent",center.X,center.Z,16);
            }
        }

        private static bool ValidName(string name)
        {
            if(string.IsNullOrWhiteSpace(name) || name.Length>80) return false;
            foreach(char c in name) if(char.IsControl(c) || c=='<' || c=='>') return false;
            return true;
        }

        private static bool ValidId(string id)
        {
            if (id==null || id.Length<3 || id.Length>48) return false;
            foreach(char c in id) if (!(c>='a' && c<='z') && !(c>='0' && c<='9') && c!='-') return false;
            return true;
        }

        private Position Center(int x,int y) => new Position(x*TileSpan+TileSpan/2,y*TileSpan+TileSpan/2);

        /// <summary>All homes and economic sites must share a land or ford component in the authored tile graph.</summary>
        private void ValidateConnections(List<int> required)
        {
            var visited=new bool[Tiles*Tiles];
            var queue=new Queue<int>();
            queue.Enqueue(required[0]); visited[required[0]]=true;
            while(queue.Count>0)
            {
                int cell=queue.Dequeue(),x=cell%Tiles,y=cell/Tiles;
                Visit(x-1,y); Visit(x+1,y); Visit(x,y-1); Visit(x,y+1);
            }
            foreach(int cell in required)
                if(!visited[cell]) throw new InvalidDataException("A home or neutral settlement is cut off from the land/ford network.");
            void Visit(int x,int y)
            {
                if((uint)x>=Tiles || (uint)y>=Tiles) return;
                int index=y*Tiles+x;
                if(visited[index] || rows[y][x]=='#' || rows[y][x]=='~') return;
                visited[index]=true; queue.Enqueue(index);
            }
        }

        private XElement CreateSettlement(string cls,int owner,int population,int gold,int food)
        {
            bool home=cls.EndsWith("Townhall",StringComparison.Ordinal);
            var element=new XElement("settlement",new XAttribute("id",nextSite++),
                new XAttribute("player",owner),new XAttribute("classoffirstbuilding",cls),
                new XAttribute("population",population),new XAttribute("gold",gold),new XAttribute("food",food),
                new XAttribute("maxpopulation",home?2000:500),new XAttribute("maxgold",home?20000:5000),
                new XAttribute("maxfood",home?20000:5000));
            objects.Add(element);
            return element;
        }

        private int AddObject(XElement parent,string cls,int x,int y,int owner)
        {
            int id=nextObject++;
            parent.Add(new XElement("scriptobj",new XAttribute("class",cls),new XAttribute("num",id),
                new XAttribute("x",x),new XAttribute("y",y),new XAttribute("player",owner),
                new XAttribute("healthperc",100)));
            return id;
        }

        private void AddBuilding(XElement parent,string cls,int x,int y,int owner,int radius,bool accessPoint=true)
        {
            int id=AddObject(parent,cls,x,y,owner);
            footprints.Add((x,y,radius));
            if(accessPoint)
            {
                int offset=radius+32;
                access.Add(id,new[]{x,y+offset,x,y-offset,x+offset,y,x-offset,y});
            }
        }

        /// <summary>Explicit compact town blueprint, identical service availability for every home, with its own starting army.</summary>
        private void CreateHome(int slot,Position center)
        {
            int owner=slot+1,x=center.X,y=center.Z;
            bool roman=nations[slot]=="Roman";
            string prefix=roman?"R":"G",hall=prefix+"Townhall";
            XElement site=CreateSettlement(hall,owner,120,4000,1600);
            AddBuilding(site,hall,x,y,owner,60);
            AddBuilding(site,prefix+"Barracks",x-145,y-115,owner,36);
            AddBuilding(site,prefix+"Blacksmith",x+145,y-115,owner,36,false);
            AddBuilding(site,prefix+"Tavern",x-145,y+115,owner,36);
            AddBuilding(site,roman?"RArena":"GArena1",x+145,y+115,owner,36);
            AddBuilding(site,roman?"RTemple":"GDruidHouse",x,y-180,owner,32);
            AddObject(objects,roman?"RHero08":"GHero01",x,y+155,owner);
            for(int i=0;i<4;i++)
                AddObject(objects,roman?"RHastatus":"GSwordsman",x-96+i*64,y+208,owner);
            AddObject(objects,roman?"RArcher":"GArcher",x-75,y+145,owner);
            AddObject(objects,roman?"RPriest":"GDruid",x+75,y+145,owner);
        }

        /// <summary>Materialize the six grids deterministically from the exact authored rows, never from a seed.</summary>
        public NativeWorldSource CreateWorld()
        {
            var files=new Dictionary<string,byte[]>
            {
                [NativeMapGrid.FileName(NativeGridLayer.Decoration)]=Grid(64,16,_=>0),
                [NativeMapGrid.FileName(NativeGridLayer.Height)]=Grid(32,8,t=>t=='#'?40:t=='~'||t=='='?4:14),
                [NativeMapGrid.FileName(NativeGridLayer.Light)]=Grid(32,8,_=>10),
                [NativeMapGrid.FileName(NativeGridLayer.Pass)]=Grid(PassStep,1,t=>t=='#'?1:0),
                [NativeMapGrid.FileName(NativeGridLayer.Terrain)]=Grid(64,4,t=>t=='#'?8:t=='~'?13:t=='='?12:t==':'?2:0),
                [NativeMapGrid.FileName(NativeGridLayer.Transition)]=Grid(64,4,_=>0),
                ["map.obj.xml"]=Xml(objects)
            };
            var pass=files[NativeMapGrid.FileName(NativeGridLayer.Pass)];
            int stride=Size/PassStep;
            foreach(var footprint in footprints)
                for(int y=(footprint.y-footprint.radius)/PassStep;y<=(footprint.y+footprint.radius)/PassStep;y++)
                    for(int x=(footprint.x-footprint.radius)/PassStep;x<=(footprint.x+footprint.radius)/PassStep;x++)
                    {
                        int i=y*stride+x; pass[20+(i>>3)]|=(byte)(1<<(i&7));
                    }
            return NativeWorldSource.Load(Size,Size,n=>files[n],ObjectCount,SettlementCount);
        }

        private byte[] Grid(int step,int bits,Func<char,int> sample)
        {
            int count=Size/step;
            var bytes=new byte[20+count*count*bits/8];
            bytes[0]=68; bytes[1]=73; bytes[2]=82; bytes[3]=71;
            WriteInt(bytes,4,step); WriteInt(bytes,8,bits); WriteInt(bytes,12,Size); WriteInt(bytes,16,Size);
            for(int y=0;y<count;y++) for(int x=0;x<count;x++)
            {
                int i=y*count+x, value=sample(rows[y*step/TileSpan][x*step/TileSpan]);
                if(bits==1) bytes[20+(i>>3)]|=(byte)(value<<(i&7));
                else if(bits==4) bytes[20+(i>>1)]|=(byte)(value<<((i&1)*4));
                else if(bits==8) bytes[20+i]=(byte)value;
                else { bytes[20+i*2]=(byte)value; bytes[21+i*2]=(byte)(value>>8); }
            }
            return bytes;
        }

        private static void WriteInt(byte[] bytes,int index,int value)
        { for(int i=0;i<4;i++) bytes[index+i]=(byte)(value>>(8*i)); }
        private static byte[] Xml(XElement element) => Encoding.UTF8.GetBytes(element.ToString(SaveOptions.DisableFormatting));

        public NativeScenarioMetadata CreateScenario()
        {
            var files=new Dictionary<string,byte[]>
            {
                ["game.xml"]=Xml(new XElement("game",new XElement("properties",
                    new XAttribute("adventure","0"),new XAttribute("victory_condition","1 Elimination"),
                    new XAttribute("victory_threshold","0"),new XAttribute("season",Season),
                    new XAttribute("start_map","1"),new XAttribute("start_player","0"),
                    new XAttribute("single_only","0"),new XAttribute("user_interface","0")))),
                ["map.xml"]=Xml(new XElement("map",new XElement("size",new XAttribute("x",Size),new XAttribute("y",Size))))
            };
            for(int i=0;i<16;i++)
            {
                bool active=i<PlayerCount;
                Position start=active?starts[i]:default;
                string relations=new string('0',i*8+6)+"35"+new string('0',120-i*8);
                files["player"+i+".xml"]=Xml(new XElement("playerdata",new XAttribute("id",i),
                    new XAttribute("name",active?"Player "+(i+1):""),
                    new XAttribute("race",active?nations[i]:"Roman"),
                    new XAttribute("control",active?"Both":"None"),
                    new XAttribute("startx",start.X),new XAttribute("starty",start.Z),
                    new XAttribute("AI",""),new XAttribute("allied","0"),new XAttribute("bonus","-1"),
                    new XAttribute("difficulty","3"),new XAttribute("relations",relations)));
            }
            return NativeScenarioMetadata.Load(Size,Size,n=>files[n]);
        }

        /// <summary>Attach validated access positions for the project's own blueprint to its selected map plan.</summary>
        public NativeMatchPlan PreparePlan(NativeMatchPlan plan)
        {
            if(plan==null || plan.Assembly.Source.Width!=Size || plan.Assembly.Source.Height!=Size ||
                plan.Options.PlayerCount!=PlayerCount || plan.Assembly.Source.SettlementCount!=SettlementCount ||
                plan.Assembly.Source.Objects.Count!=ObjectCount)
                throw new ArgumentException("Selected plan does not match the authored recipe.");
            return plan.WithExperimentalAccessPoints(access).UseProjectAuthoredPresentation();
        }
    }
}
