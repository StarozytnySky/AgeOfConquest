using System;

namespace Aoc.Simulation
{
    public enum WorldSeason { Spring, Summer, Autumn, Winter }
    public enum WeatherMode { Clear, Overcast, Rain, Snow, Seasonal }
    public enum WorldWeather { Clear, Overcast, Rain, Snow }

    /// <summary>Immutable environmental observation, independent of graphics and wall-clock time.</summary>
    public readonly struct EnvironmentState
    {
        public readonly WorldSeason Season;
        public readonly WorldWeather Weather;
        public readonly int MinuteOfDay, DaylightPermille, WindPermille;

        /// <summary>Record the clock, light and weather at one simulation tick.</summary>
        public EnvironmentState(WorldSeason season, WorldWeather weather, int minute, int daylight, int wind)
        {
            Season = season; Weather = weather; MinuteOfDay = minute; DaylightPermille = daylight; WindPermille = wind;
        }
    }

    /// <summary>Versioned, stateless environmental calendar. No movement or combat rules depend on it yet.</summary>
    public sealed class WorldEnvironment
    {
        public const int GeneratorVersion = 1;
        public const int DayTicks = 8 * 60 * Match.TicksPerSecond;
        public const int WeatherPeriodTicks = 120 * Match.TicksPerSecond;
        public WorldSeason Season { get; }
        public WeatherMode Mode { get; }
        public bool DayNightCycle { get; }
        public int Seed { get; }

        /// <summary>Validate the scenario options once before any state is sampled.</summary>
        public WorldEnvironment(int seed, WorldSeason season = WorldSeason.Summer, WeatherMode mode = WeatherMode.Clear, bool dayNightCycle = false)
        {
            if (!Enum.IsDefined(typeof(WorldSeason), season)) throw new ArgumentOutOfRangeException(nameof(season));
            if (!Enum.IsDefined(typeof(WeatherMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            Seed = seed; Season = season; Mode = mode; DayNightCycle = dayNightCycle;
        }

        /// <summary>Sample a nonnegative simulation tick; the initial clock is noon, with fixed noon when disabled.</summary>
        public EnvironmentState AtTick(long tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            int minute = DayNightCycle ? (720 + (int)(tick % DayTicks * 1440 / DayTicks)) % 1440 : 720;
            // Dawn and dusk are continuous integer ramps; retain light at night for RTS readability.
            int distance = Math.Abs(minute - 720);
            int daylight = distance <= 300 ? 1000 : distance >= 480 ? 350 : 1000 - (distance - 300) * 650 / 180;
            WorldWeather weather = Mode == WeatherMode.Seasonal ? SeasonalWeather(tick / WeatherPeriodTicks) : (WorldWeather)Mode;
            int wind = weather == WorldWeather.Clear ? 250 : weather == WorldWeather.Overcast ? 450 : weather == WorldWeather.Rain ? 850 : 550;
            return new EnvironmentState(Season, weather, minute, daylight, wind);
        }

        /// <summary>Choose reproducible weather per period, including snow only during winter in automatic mode.</summary>
        private WorldWeather SeasonalWeather(long period)
        {
            uint hash;
            unchecked
            {
                hash = (uint)Seed ^ (uint)period * 0x9E3779B9u ^ (uint)(period >> 32) * 0x85EBCA6Bu ^ (uint)Season * 0xC2B2AE35u;
                hash ^= hash >> 16; hash *= 0x7FEB352Du; hash ^= hash >> 15; hash *= 0x846CA68Bu; hash ^= hash >> 16;
            }
            int roll = (int)(hash % 100);
            int clear = Season == WorldSeason.Summer ? 70 : Season == WorldSeason.Spring ? 50 : Season == WorldSeason.Autumn ? 40 : 35;
            if (roll < clear) return WorldWeather.Clear;
            if (roll < clear + 20) return WorldWeather.Overcast;
            return Season == WorldSeason.Winter ? WorldWeather.Snow : WorldWeather.Rain;
        }
    }
}
