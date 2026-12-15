using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private int selectedTeutonCamp = -1;
        private bool ShowsTeutonCamp => match != null && selection.Count == 0 && selectedSettlement < 0 &&
            !HasStructureSelection && selectedTeutonCamp >= 0 && selectedTeutonCamp < match.TeutonCampCount &&
            (match.Fog == null || match.Fog.At(0,match.TeutonCampAt(selectedTeutonCamp).Position) == FogState.Visible);

        /// <summary>Pick the visible camp art in tactical mode; use the same compact marker as drawing in overview mode.</summary>
        private bool TryPickTeutonCamp(Vector2 screen)
        {
            for (int i=0;i<match.TeutonCampCount;i++)
            {
                var camp=match.TeutonCampAt(i);
                if (match.Fog != null && match.Fog.At(0,camp.Position) != FogState.Visible) continue;
                bool hit;
                if (!IsStrategicView && classicSettlements?.UsesLocalMapObjects == true)
                    hit=classicSettlements.HitTeutonCamp(view,chunkRenderer,camp.Position,screen);
                else
                {
                    Vector3 p=view.WorldToScreenPoint(ToWorld(camp.Position));
                    float radius=IsStrategicView?11f*BattleLayout.Scale:18f*BattleLayout.Scale;
                    hit=p.z>0 && (screen-new Vector2(p.x,p.y)).sqrMagnitude<=radius*radius;
                }
                if (!hit) continue;
                selectedTeutonCamp=i; selectedSettlement=selectedStructure=-1;
                selection.Clear(); selectedIds.Clear();
                return true;
            }
            return false;
        }

        /// <summary>Expose only a currently visible camp; foreign held troops are not exposed as controllable units.</summary>
        private bool DrawNativeTeutonPanel(ClassicBattleLayout layout)
        {
            if (!ShowsTeutonCamp) return false;
            var camp=match.TeutonCampAt(selectedTeutonCamp);
            DrawNativeValue(layout.SelectionValueRow(0,true),"population",$"{camp.Count}/{camp.Capacity}");
            if (camp.Owner != 0) return true;
            var counts=new System.Collections.Generic.SortedDictionary<ClassicUnitClass,int>();
            for (int i=0;i<match.TeutonTroopCount(selectedTeutonCamp);i++)
            {
                var troop=match.TeutonTroopAt(selectedTeutonCamp,i);
                if (!troop.Alive || troop.Outside || troop.Uprising) continue;
                counts.TryGetValue(troop.ClassId,out int count);
                counts[troop.ClassId]=count+1;
            }
            int slot=0;
            foreach (var pair in counts)
            {
                if (slot>=layout.NativeHolderSlots) break;
                DrawNativeHolderCard(layout,slot++,pair.Key.ToString().ToLowerInvariant(),pair.Value.ToString(),false);
            }
            return true;
        }

        private float StrategicMarkerRadius(SettlementKind kind) =>
            (Match.IsTownHall(kind)?15f:11f)*BattleLayout.Scale;

        /// <summary>Draw an overview marker around the actual settlement center, never a territory label.</summary>
        private void DrawStrategicSiteMarker(ClassicBattleLayout layout,int site,SettlementState state,bool current)
        {
            Vector3 p=view.WorldToScreenPoint(ToWorld(state.Position));
            Vector2 point=layout.PanelPoint(new Vector2(p.x,p.y));
            if (p.z<=0 || point.y<layout.Top.yMax || point.y>=layout.Bottom.yMin || point.x<0 || point.x>=layout.Width) return;
            float radius=StrategicMarkerRadius(state.Kind);
            Rect rect=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
            Color owner=current && state.Owner>=0 ? ClassicPlayerColors.At(match,state.Owner) : Color.black;
            battleHud.StrategicMarker(rect,owner,null,selectedSettlement==site);
            if (classicSettlements!=null && classicSettlements.TryStrategicSiteArt(site,state.Kind,out Texture2D texture,out Rect uv,out float aspect))
                battleHud.AtlasIcon(new Rect(rect.x+2,rect.y+2,Mathf.Max(1,rect.width-4),Mathf.Max(1,rect.height-4)),texture,uv,aspect);
            else
                battleHud.Icon(new Rect(rect.x+2,rect.y+2,Mathf.Max(1,rect.width-4),Mathf.Max(1,rect.height-4)),
                    localHud?.Get("portrait-"+SettlementPortraitKey(state)));
        }

        /// <summary>Show visible field HP, map navigation footprint, and owned supply routes using one clipped overlay.</summary>
        private void DrawClassicWorldOverlay(ClassicBattleLayout layout)
        {
            Rect area=Rect.MinMaxRect(0,layout.Top.yMax,layout.Width,layout.Bottom.yMin);
            if (IsStrategicView && match.ClassicRules)
            {
                if (showSupplyRoutes)
                {
                    for (int source=0;source<match.SettlementCount;source++)
                    {
                        if (!match.TryGetKnownSettlement(0,source,out var from,out bool current) || !current || from.Owner!=0) continue;
                        int target=match.TributeTarget(source);
                        if (target<0 || !match.TryGetKnownSettlement(0,target,out var to,out _)) continue;
                        Vector3 a=view.WorldToScreenPoint(ToWorld(from.Position)), b=view.WorldToScreenPoint(ToWorld(to.Position));
                        if (a.z<=0 || b.z<=0) continue;
                        Vector2 start=layout.PanelPoint(new Vector2(a.x,a.y)), end=layout.PanelPoint(new Vector2(b.x,b.y));
                        Vector2 direction=end-start;
                        if (direction.sqrMagnitude<16f) continue;
                        Color color=from.Kind==SettlementKind.Village?new Color(.72f,1f,.45f):new Color(1f,.8f,.3f);
                        battleHud.WorldLine(start,end,2f*layout.Scale,Color.black);
                        battleHud.WorldLine(start,end,Mathf.Max(1,layout.Scale),color);
                        Vector2 unit=direction.normalized, normal=new Vector2(-unit.y,unit.x);
                        Vector2 tip=Vector2.Lerp(start,end,.65f);
                        float arrow=8f*layout.Scale;
                        battleHud.WorldLine(tip-unit*arrow+normal*arrow*.55f,tip,2f*layout.Scale,color);
                        battleHud.WorldLine(tip-unit*arrow-normal*arrow*.55f,tip,2f*layout.Scale,color);
                    }
                }
                for (int i=0;i<match.SettlementCount;i++)
                    if (match.TryGetKnownSettlement(0,i,out var site,out bool current)) DrawStrategicSiteMarker(layout,i,site,current);
                for (int i=0;i<match.TeutonCampCount;i++)
                {
                    var camp=match.TeutonCampAt(i);
                    if (match.Fog!=null && match.Fog.At(0,camp.Position)!=FogState.Visible) continue;
                    Vector3 p=view.WorldToScreenPoint(ToWorld(camp.Position));
                    Vector2 point=layout.PanelPoint(new Vector2(p.x,p.y));
                    if (p.z<=0 || !area.Contains(point)) continue;
                    float radius=11f*layout.Scale;
                    var rect=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
                    battleHud.StrategicMarker(rect,camp.Owner>=0?ClassicPlayerColors.At(match,camp.Owner):Color.black,
                        localHud?.Get("portrait-teuton-camp"),selectedTeutonCamp==i);
                    if (classicSettlements!=null && classicSettlements.TryCampArt(out var tex,out Rect uv,out float aspect))
                        battleHud.AtlasIcon(new Rect(rect.x+2,rect.y+2,Mathf.Max(1,rect.width-4),Mathf.Max(1,rect.height-4)),tex,uv,aspect);
                }
                // Project the saved tactical viewport, not the current overview camera's footprint.
                Rect tactical=Rect.MinMaxRect(0,layout.Bottom.height/layout.Height,1,1-layout.Top.height/layout.Height);
                Vector2 first=default, previous=default;
                for (int i=0;i<4;i++)
                {
                    Vector3 world=cameraRig.TacticalFocus+cameraRig.Offset(new Vector2(i==1||i==2?tactical.xMax:tactical.xMin,
                        i>=2?tactical.yMax:tactical.yMin),view.aspect,cameraRig.TacticalZoom);
                    Vector3 p=view.WorldToScreenPoint(world);
                    Vector2 point=layout.PanelPoint(new Vector2(p.x,p.y));
                    if (i==0) first=point;
                    else battleHud.WorldLine(previous,point,Mathf.Max(1,layout.Scale),Color.white);
                    previous=point;
                }
                battleHud.WorldLine(previous,first,Mathf.Max(1,layout.Scale),Color.white);
            }
            else if (!IsStrategicView && (showWorldHealthBars || match.ClassicRules && selectedIds.Count>0))
            {
                for (int i=0;i<match.UnitCount;i++)
                {
                    UnitState unit=match.UnitAt(i);
                    if ((!showWorldHealthBars && !selectedIds.Contains(unit.Id)) || !match.CanSeeUnit(0,unit) || preferences.hideEnemyHealthBars && match.IsHostile(0,unit.Faction) ||
                        chunkRenderer!=null && !chunkRenderer.IsVisible(unit.Position)) continue;
                    int maximum=match.GetUnitSpec(unit).Health;
                    if (maximum<=0) continue;
                    Vector3 origin=ToWorld(unit.Position);
                    if (chunkRenderer!=null) origin.y=chunkRenderer.SurfaceHeight(unit.Position);
                    DrawHealth(origin,unit.Health,maximum,match.IsHostile(0,unit.Faction),unit.ClassId==ClassicUnitClass.Hero,unit.Id);
                }
                for (int camp=0;showWorldHealthBars && camp<match.TeutonCampCount;camp++)
                {
                    var tent=match.TeutonCampAt(camp);
                    bool enemy=tent.Owner<0 || match.IsHostile(0,tent.Owner);
                    for (int j=0;j<match.TeutonTroopCount(camp);j++)
                    {
                        var troop=match.TeutonTroopAt(camp,j);
                        bool hostile=enemy || troop.Uprising;
                        if (!troop.Alive || !troop.Outside || preferences.hideEnemyHealthBars && hostile ||
                            match.Fog!=null && match.Fog.At(0,troop.Position)!=FogState.Visible ||
                            chunkRenderer!=null && !chunkRenderer.IsVisible(troop.Position)) continue;
                        // Use the same class definition as the native camp roster.
                        DrawHealth(ToWorld(troop.Position),troop.Health,ClassicUnitCatalog.Get(troop.ClassId).Health,hostile,false);
                    }
                }
            }
            battleHud.FlushWorldOverlay(area);

            void DrawHealth(Vector3 origin,int health,int maximum,bool hostile,bool hero,int unitId=-1)
            {
                if (maximum<=0 || health<=0) return;
                Vector3 p=view.WorldToScreenPoint(origin);
                float scale=layout.Scale;
                Vector2 point=layout.PanelPoint(new Vector2(p.x,p.y));
                // Classic units are camera-facing sprites; use a screen-space head offset.
                float pixelsPerUnit=view.pixelHeight/Mathf.Max(.01f,view.orthographicSize*2f);
                float width=Mathf.Clamp(pixelsPerUnit*.38f,18f*scale,48f*scale);
                float lift=Mathf.Clamp(pixelsPerUnit*(hero ? .95f : .77f),18f*scale,90f*scale);
                if (unitId>=0 && spriteRenderer!=null && spriteRenderer.TryUnitScreenBounds(unitId,view,out Rect body))
                {
                    point=layout.PanelPoint(new Vector2(body.center.x,body.yMax));
                    lift=3*scale;
                    width=Mathf.Clamp(body.width*.75f,14f*scale,40f*scale);
                }
                Rect bar=new Rect(point.x-width*.5f,point.y-lift,width,Mathf.Max(3f,4f*scale));
                if (p.z<=0 || !area.Overlaps(bar) || IsOverHud(new Vector2(p.x,p.y))) return;
                battleHud.WorldRect(bar,new Color(0,0,0,.92f));
                battleHud.WorldRect(new Rect(bar.x+1,bar.y+1,Mathf.Max(0,bar.width-2)*Mathf.Clamp01(health/(float)maximum),
                    Mathf.Max(0,bar.height-2)),hostile?new Color(.91f,.19f,.14f):new Color(.35f,.83f,.22f));
            }
        }

        /// <summary>Draw provisional labels and projectile markers only on currently visible terrain.</summary>
        private void DrawWildlifeAndSiegeHud()
        {
            if (IsStrategicView) return;
            for (int i = 0; i < match.WildlifeCount; i++)
            {
                var animal = match.WildlifeAt(i);
                if (animal.Neutral && (spriteRenderer == null || !spriteRenderer.HasWildlifeBody(animal.Id)) && (match.Fog == null || match.Fog.At(0,animal.Position) == FogState.Visible))
                    DrawWildlifeLabel(animal.Position,animal.ClassId,0,false);
                else if (animal.ControlledUnit >= 0 && match.TryGetUnit(animal.ControlledUnit,out UnitState unit) && match.CanSeeUnit(0,unit))
                    DrawWildlifeLabel(unit.Position,unit.ClassId,unit.Health,selectedIds.Contains(unit.Id));
            }
            for (int i=0;i<match.NativeGuardCount;i++)
            {
                var guard=match.NativeGuardAt(i);
                if (guard.Alive && (spriteRenderer==null || !spriteRenderer.HasNativeGuardBody(guard.SourceId)) &&
                    (match.Fog==null || match.Fog.At(0,guard.Position)==FogState.Visible))
                    DrawWildlifeLabel(guard.Position,guard.ClassId,guard.Health,false);
            }
            for (int camp = 0; camp < match.TeutonCampCount; camp++)
            {
                var tent = match.TeutonCampAt(camp);
                if (match.Fog == null || match.Fog.At(0,tent.Position) == FogState.Visible)
                    DrawNeutralLabel(tent.Position,"Teuton camp " + tent.Count + "/" + tent.Capacity,false);
                for (int i = 0; i < match.TeutonTroopCount(camp); i++)
                {
                    var troop = match.TeutonTroopAt(camp,i);
                    if (troop.Alive && troop.Outside && (spriteRenderer == null || !spriteRenderer.HasCampTroopBody(camp,troop.Id)) && (match.Fog == null || match.Fog.At(0,troop.Position) == FogState.Visible))
                        DrawWildlifeLabel(troop.Position,troop.ClassId,troop.Health,false);
                }
            }
            if (spriteRenderer == null || !spriteRenderer.HasSiegeStoneArt) for (int i = 0; i < match.SiegeProjectileCount; i++)
            {
                var shot = match.SiegeProjectileAt(i);
                float t = ClassicSpriteArmyRenderer.SiegeProgress(shot,match.Tick,MovementPresentationAlpha);
                Position ground = ClassicSpriteArmyRenderer.SiegeGround(shot,t);
                if (chunkRenderer != null && !chunkRenderer.IsVisible(ground)) continue;
                if (match.Fog != null && match.Fog.At(0,ground) != FogState.Visible) continue;
                Vector3 point = ToWorld(ground);
                if (chunkRenderer != null) point.y = chunkRenderer.SurfaceHeight(ground);
                point.y += ClassicSpriteArmyRenderer.SiegeLift(t);
                Vector3 screen = view.WorldToScreenPoint(point);
                if (screen.z <= 0 || !view.pixelRect.Contains(new Vector2(screen.x,screen.y)) || IsOverHud(new Vector2(screen.x,screen.y))) continue;
                float scale = BattleLayout.Scale;
                battleHud.Label(new Rect(screen.x-9*scale,Screen.height-screen.y-9*scale,18*scale,18*scale),"●",14*scale,true);
            }
        }
        /// <summary>Render the class and health of a visible independent creature or camp troop.</summary>
        private void DrawWildlifeLabel(Position position,ClassicUnitClass kind,int health,bool selected) =>
            DrawNeutralLabel(position,kind+(health > 0 ? " "+health : ""),selected);

        /// <summary>Draw a temporary world-space label until native art is integrated.</summary>
        private void DrawNeutralLabel(Position position,string label,bool selected)
        {
            Vector3 screen = view.WorldToScreenPoint(ToWorld(position)+Vector3.up);
            if (screen.z <= 0 || !view.pixelRect.Contains(new Vector2(screen.x,screen.y)) || IsOverHud(new Vector2(screen.x,screen.y))) return;
            float scale = BattleLayout.Scale;
            var rect = new Rect(screen.x-45*scale,Screen.height-screen.y-12*scale,90*scale,24*scale);
            battleHud.Box(rect,"",false,selected);
            battleHud.Label(rect,label,11*scale,true);
        }
    }
}
