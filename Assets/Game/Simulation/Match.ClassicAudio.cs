using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Presentation-only snapshot of a visible, committed attack action.</summary>
    public readonly struct ClassicAttackAudio
    {
        public readonly UnitState Unit;
        public readonly string SourceClass;
        public readonly int Tick;
        internal ClassicAttackAudio(UnitState unit,string sourceClass,int tick)
        { Unit=unit; SourceClass=sourceClass; Tick=tick; }
    }

    public sealed partial class Match
    {
        public const int ClassicAttackAudioCapacity = 512;
        private List<ClassicAttackAudio> classicAttackAudio;

        /// <summary>Optional presentation consumer; the authoritative state and combat clock are unchanged.</summary>
        public void SetClassicAudioPresentation(bool enabled)
        {
            if (enabled) classicAttackAudio ??= new List<ClassicAttackAudio>(ClassicAttackAudioCapacity);
            else classicAttackAudio = null;
        }

        /// <summary>Consume the bounded local event batch once; not a replay or simulation command.</summary>
        public void DrainClassicAttackAudio(List<ClassicAttackAudio> destination)
        {
            destination.Clear();
            if (classicAttackAudio == null) return;
            foreach (var entry in classicAttackAudio)
                if ((long)Tick-entry.Tick <= TicksPerSecond/2 &&
                    (Fog == null || Fog.At(0,entry.Unit.Position)==FogState.Visible)) destination.Add(entry);
            classicAttackAudio.Clear();
        }

        /// <summary>Record the source catapult attack sound only when a visible stone is actually launched.</summary>
        private void RecordClassicCatapultAudio(ClassicStructureState source)
        {
            if (classicAttackAudio == null || classicAttackAudio.Count >= ClassicAttackAudioCapacity ||
                !CanSeeStructure(0,source.Id)) return;
            var presentation = new UnitState { ClassId=ClassicUnitClass.Catapult, Position=source.Position, Faction=source.Owner };
            classicAttackAudio.Add(new ClassicAttackAudio(presentation,"catapult",Tick));
        }

        /// <summary>Only observed attack actions enter the presentation queue; overload drops excess audio.</summary>
        private void RecordClassicAttackAudio(UnitState unit)
        {
            if (classicAttackAudio == null || classicAttackAudio.Count >= ClassicAttackAudioCapacity ||
                !CanSeeUnit(0,unit)) return;
            nativeUnitVisualClasses.TryGetValue(unit.Id,out string sourceClass);
            classicAttackAudio.Add(new ClassicAttackAudio(unit,sourceClass,Tick));
        }
    }
}
