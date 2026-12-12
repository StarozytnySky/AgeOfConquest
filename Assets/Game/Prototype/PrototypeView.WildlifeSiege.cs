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
                if (animal.Neutral && (match.Fog == null || match.Fog.At(0,animal.Position) == FogState.Visible))
                    DrawWildlifeLabel(animal.Position,animal.ClassId,0,false);
                else if (animal.ControlledUnit >= 0 && match.TryGetUnit(animal.ControlledUnit,out UnitState unit) && match.CanSeeUnit(0,unit))
                    DrawWildlifeLabel(unit.Position,unit.ClassId,unit.Health,selectedIds.Contains(unit.Id));
            }
            if (spriteRenderer == null || !spriteRenderer.HasSiegeStoneArt) for (int i = 0; i < match.SiegeProjectileCount; i++)
            {
                var shot = match.SiegeProjectileAt(i);
                float t = Mathf.Clamp01((match.Tick-shot.LaunchTick)/(float)(shot.ImpactTick-shot.LaunchTick));
                Vector3 point = Vector3.Lerp(ToWorld(shot.Origin),ToWorld(shot.Impact),t);
                var ground = new Position(Mathf.RoundToInt(point.x*1000),Mathf.RoundToInt(point.z*1000));
                if (match.Fog != null && match.Fog.At(0,ground) != FogState.Visible) continue;
                point.y += 1+Mathf.Sin(t*Mathf.PI)*4;
                Vector3 screen = view.WorldToScreenPoint(point);
                if (screen.z <= 0 || !view.pixelRect.Contains(new Vector2(screen.x,screen.y)) || IsOverHud(new Vector2(screen.x,screen.y))) continue;
                float scale = BattleLayout.Scale;
                battleHud.Label(new Rect(screen.x-9*scale,Screen.height-screen.y-9*scale,18*scale,18*scale),"●",14*scale,true);
            }
        }
        private void DrawWildlifeLabel(Position position,ClassicUnitClass kind,int health,bool selected)
        {
            Vector3 screen = view.WorldToScreenPoint(ToWorld(position)+Vector3.up);
            if (screen.z <= 0 || !view.pixelRect.Contains(new Vector2(screen.x,screen.y)) || IsOverHud(new Vector2(screen.x,screen.y))) return;
            float scale = BattleLayout.Scale;
            var rect = new Rect(screen.x-45*scale,Screen.height-screen.y-12*scale,90*scale,24*scale);
            battleHud.Box(rect,"",false,selected);
            battleHud.Label(rect,kind+(health > 0 ? " "+health : ""),11*scale,true);
        }
    }
}
