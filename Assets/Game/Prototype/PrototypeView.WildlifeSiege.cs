using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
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
