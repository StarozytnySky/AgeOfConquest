using Aoc.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private bool researchOpen, pendingWrath;
        private ClassicRitual? pendingRitual;
        private SettlementService researchService = SettlementService.Blacksmith;
        private int researchPage;
        private const int ResearchPageSize = 5;
        private Rect ResearchToggleRect() { var r = GarrisonRect(); r.x += r.width + 4 * BattleLayout.Scale; r.width = 190 * BattleLayout.Scale; return r; }
        private Rect ResearchPanelRect()
        {
            var r = ResearchToggleRect(); float s = BattleLayout.Scale; r.y += r.height + 2*s; r.width = 410*s; r.height = 242*s; return r;
        }
        private Rect ResearchServiceRect() { var r = ResearchPanelRect(); float s = BattleLayout.Scale; return new Rect(r.x+3*s,r.y+3*s,r.width-6*s,30*s); }
        private Rect ResearchRowRect(int row) { var r=ResearchPanelRect(); float s=BattleLayout.Scale; return new Rect(r.x+3*s,r.y+(36+row*32)*s,r.width-6*s,30*s); }
        private Rect ResearchPageRect(bool next) { var r=ResearchPanelRect(); float s=BattleLayout.Scale; return new Rect(r.x+(next? r.width-93*s:3*s),r.y+201*s,90*s,36*s); }
        private int ResearchRowIndex(int row)
        {
            int skip = researchPage * ResearchPageSize + row;
            for(int i=0;i<ClassicResearch.Count;i++)
            {
                var d=ClassicResearch.At(i);
                if(d.Service!=researchService || d.Nation!=Civilization.Common && d.Nation!=match.NationOf(0)) continue;
                if(skip--==0) return i;
            }
            return -1;
        }
        private int ResearchPageCount()
        {
            int count=0;
            for(int i=0;i<ClassicResearch.Count;i++) { var d=ClassicResearch.At(i); if(d.Service==researchService && (d.Nation==Civilization.Common || d.Nation==match.NationOf(0))) count++; }
            return Mathf.Max(1,(count+ResearchPageSize-1)/ResearchPageSize);
        }
        private bool ShowsResearch => !BuildingCommandContext && ShowsGarrison && match.InfrastructureEnabled;
        private bool HasSacrificeSelection(bool wrath)
        {
            if (!match.InfrastructureEnabled || !match.HasPlayerResearch(0,wrath?"Wrath of Jupiter":"Mass Heal")) return false;
            foreach(int id in selection) if(wrath?match.CanWrath(0,id):match.CanMassHeal(0,id)) return true;
            return false;
        }
        private Rect SacrificeRect(bool wrath)
        {
            var r=GarrisonRect(); r.y += wrath ? 40*BattleLayout.Scale : 0; r.width=230*BattleLayout.Scale; return r;
        }
        private bool HasRitualSelection(ClassicRitual kind)
        {
            foreach (int id in selection) if (match.CanCastRitual(0,id,kind)) return true;
            return false;
        }
        private Rect RitualRect(ClassicRitual kind)
        {
            var r = SacrificeRect(false); r.y += (2 + (int)kind) * 40 * BattleLayout.Scale; return r;
        }
        private bool BlocksRitualHud(Vector2 point)
        {
            for (int i=0;i<4;i++) if (HasRitualSelection((ClassicRitual)i) && RitualRect((ClassicRitual)i).Contains(point)) return true;
            return false;
        }
        private bool HandleRitualGround(Vector2 screen)
        {
            if (!pendingRitual.HasValue) return false;
            var kind = pendingRitual.Value; pendingRitual = null;
            if (TryGroundOrderPoint(screen,out Position point))
            {
                moveFeedbackAccepted = match.QueueRitual(0,selection,kind,point);
                moveFeedbackUnit=-1; moveFeedbackPosition = point; moveFeedbackStarted = Time.unscaledTime;
            }
            return true;
        }
        private bool BlocksInfrastructureHud(Vector2 point) => BlocksRitualHud(point) ||
            (ShowsResearch && (ResearchToggleRect().Contains(point) || researchOpen && ResearchPanelRect().Contains(point))) ||
            (HasSacrificeSelection(false) && SacrificeRect(false).Contains(point)) || (HasSacrificeSelection(true) && SacrificeRect(true).Contains(point));
        private bool HandleInfrastructureHud(Mouse mouse,Vector2 point)
        {
            if (!BlocksInfrastructureHud(point)) return false;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (BlocksRitualHud(point))
                {
                    for (int i=0;i<4;i++) if (HasRitualSelection((ClassicRitual)i) && RitualRect((ClassicRitual)i).Contains(point))
                    {
                        var kind = (ClassicRitual)i;
                        bool arm = pendingRitual != kind;
                        TryCancelHudTarget();
                        if (arm) pendingRitual = kind;
                        break;
                    }
                }
                else if (ShowsResearch && ResearchToggleRect().Contains(point)) { researchOpen=!researchOpen; researchPage=0; }
                else if (ShowsResearch && researchOpen && ResearchPanelRect().Contains(point))
                {
                    if (ResearchServiceRect().Contains(point)) { researchService=(SettlementService)(((int)researchService+1)%ClassicResearch.ServiceCount); researchPage=0; }
                    else if (ResearchPageRect(false).Contains(point)) researchPage=Mathf.Max(0,researchPage-1);
                    else if (ResearchPageRect(true).Contains(point)) researchPage=Mathf.Min(ResearchPageCount()-1,researchPage+1);
                    else for(int row=0;row<ResearchPageSize;row++) if(ResearchRowRect(row).Contains(point))
                    { int index=ResearchRowIndex(row); if(index>=0) match.QueueResearch(0,selectedSettlement,index); break; }
                }
                else if (HasSacrificeSelection(false) && SacrificeRect(false).Contains(point))
                { TryCancelHudTarget(); foreach(int id in selection) match.QueueMassHeal(0,id); }
                else if (HasSacrificeSelection(true) && SacrificeRect(true).Contains(point))
                { bool arm = !pendingWrath; TryCancelHudTarget(); pendingWrath = arm; }
            }
            return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
        }
        private bool HandleWrathTarget(int enemy)
        {
            if (!pendingWrath) return false;
            pendingWrath=false;
            if (enemy>=0) foreach(int id in selection) match.QueueWrath(0,id,enemy);
            return true;
        }
        private void DrawInfrastructureHud()
        {
            float s=BattleLayout.Scale;
            if (ShowsResearch)
            {
                battleHud.Box(ResearchToggleRect(),researchOpen?"Close services":"Town services");
                if (researchOpen)
                {
                    researchPage=Mathf.Clamp(researchPage,0,ResearchPageCount()-1);
                    battleHud.Box(ResearchPanelRect(),"");
                    int remaining=match.ResearchRemaining(0,selectedSettlement,researchService), queued=match.RecruitmentPending(0,selectedSettlement,researchService);
                    string title=$"{researchService} | queue {queued}";
                    if(remaining>0) title+=$" | research {(remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s";
                    else if(match.TryGetRecruitmentProgress(0,selectedSettlement,researchService,out var recruit,out int ticks,out int count))
                        title+=$" | {L(ClassicUnitCatalog.Get(recruit).Name)} x{count} {(ticks == 0 ? "Ready" : $"{(ticks+Match.TicksPerSecond-1)/Match.TicksPerSecond}s")}";
                    battleHud.Box(ResearchServiceRect(),title+"  >");
                    for(int row=0;row<ResearchPageSize;row++)
                    {
                        int index=ResearchRowIndex(row); if(index<0) break;
                        var d=ClassicResearch.At(index); var status=match.GetResearchStatus(0,selectedSettlement,index);
                        var rect=ResearchRowRect(row); battleHud.Box(rect,"",false,status==ResearchStatus.Completed);
                        battleHud.Label(rect,$"{d.Name} | {d.Gold}g / {d.Seconds}s | {status}",12*s);
                    }
                    battleHud.Box(ResearchPageRect(false),"< Prev"); battleHud.Box(ResearchPageRect(true),"Next >");
                    var panel=ResearchPanelRect(); battleHud.Label(new Rect(panel.x+95*s,panel.y+201*s,panel.width-190*s,36*s),$"{researchPage+1}/{ResearchPageCount()}",12*s,true);
                }
            }
            for (int i=0;i<4;i++)
            {
                var kind = (ClassicRitual)i;
                if (HasRitualSelection(kind))
                    DrawFidelityCommand(RitualRect(kind),pendingRitual == kind ? kind + ": right-click ground" : kind.ToString(),
                        kind == ClassicRitual.CloudOfPlague ? "mist" : kind == ClassicRitual.BeastControl ? "possess" : null,pendingRitual == kind);
            }
            if (HasSacrificeSelection(false)) DrawFidelityCommand(SacrificeRect(false),"Mass Heal (sacrifice druid)","mass-healing");
            if (HasSacrificeSelection(true)) battleHud.Box(SacrificeRect(true),pendingWrath?"Wrath: right-click enemy":"Wrath of Jupiter",false,pendingWrath);
        }
    }
}
