using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Validate the deterministic environment clock and its separation from gameplay.</summary>
    public sealed class WorldEnvironmentTests
    {
        /// <summary>Fixed daylight and explicit weather remain constant at arbitrarily late ticks.</summary>
        [TestCase(WeatherMode.Clear, WorldWeather.Clear)]
        [TestCase(WeatherMode.Overcast, WorldWeather.Overcast)]
        [TestCase(WeatherMode.Rain, WorldWeather.Rain)]
        [TestCase(WeatherMode.Snow, WorldWeather.Snow)]
        public void FixedSettingsRemainConstant(WeatherMode mode, WorldWeather weather)
        {
            var environment = new WorldEnvironment(-17, WorldSeason.Winter, mode);
            foreach (long tick in new[] { 0L, 1L, 9600L, long.MaxValue })
            {
                EnvironmentState state = environment.AtTick(tick);
                Assert.That(state.Season, Is.EqualTo(WorldSeason.Winter));
                Assert.That(state.Weather, Is.EqualTo(weather));
                Assert.That(state.MinuteOfDay, Is.EqualTo(720));
                Assert.That(state.DaylightPermille, Is.EqualTo(1000));
                Assert.That(state.WindPermille, Is.InRange(0, 1000));
            }
        }

        /// <summary>Daylight wraps every eight simulation minutes with noon at tick zero and a readable midnight.</summary>
        [Test]
        public void DayNightWrapsWithBoundedLight()
        {
            var environment = new WorldEnvironment(17, dayNightCycle: true);
            int period = WorldEnvironment.DayTicks;
            Assert.That(environment.AtTick(0).MinuteOfDay, Is.EqualTo(720));
            Assert.That(environment.AtTick(period / 4).MinuteOfDay, Is.EqualTo(1080));
            Assert.That(environment.AtTick(period / 2).MinuteOfDay, Is.Zero);
            Assert.That(environment.AtTick(period / 2).DaylightPermille, Is.EqualTo(350));
            Assert.That(environment.AtTick(period * 3 / 4).MinuteOfDay, Is.EqualTo(360));
            Assert.That(environment.AtTick(period).MinuteOfDay, Is.EqualTo(720));
            for (int tick = 0; tick < period; tick++)
            {
                EnvironmentState state = environment.AtTick(tick);
                Assert.That(state.MinuteOfDay, Is.InRange(0, 1439));
                Assert.That(state.DaylightPermille, Is.InRange(350, 1000));
                Assert.That(Math.Abs(state.DaylightPermille - environment.AtTick(tick + 1).DaylightPermille), Is.LessThanOrEqualTo(4));
            }
        }

        /// <summary>Automatic weather is seeded, constant within a period and season-appropriate.</summary>
        [TestCase(WorldSeason.Spring)]
        [TestCase(WorldSeason.Summer)]
        [TestCase(WorldSeason.Autumn)]
        [TestCase(WorldSeason.Winter)]
        public void SeasonalWeatherIsDeterministic(WorldSeason season)
        {
            var first = new WorldEnvironment(int.MinValue, season, WeatherMode.Seasonal, true);
            var second = new WorldEnvironment(int.MinValue, season, WeatherMode.Seasonal, true);
            var other = new WorldEnvironment(int.MaxValue, season, WeatherMode.Seasonal, true);
            bool different = false, precipitation = false;
            for (int i = 0; i < 128; i++)
            {
                long start = (long)i * WorldEnvironment.WeatherPeriodTicks;
                WorldWeather weather = first.AtTick(start).Weather;
                Assert.That(second.AtTick(start).Weather, Is.EqualTo(weather));
                Assert.That(first.AtTick(start + WorldEnvironment.WeatherPeriodTicks - 1).Weather, Is.EqualTo(weather));
                Assert.That(weather, Is.Not.EqualTo(season == WorldSeason.Winter ? WorldWeather.Rain : WorldWeather.Snow));
                different |= other.AtTick(start).Weather != weather;
                precipitation |= weather == WorldWeather.Snow || weather == WorldWeather.Rain;
            }
            Assert.That(different, Is.True);
            Assert.That(precipitation, Is.True);
        }

        /// <summary>Invalid options and negative ticks fail explicitly instead of creating corrupt state.</summary>
        [Test]
        public void InvalidOptionsAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEnvironment(0, (WorldSeason)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEnvironment(0, mode: (WeatherMode)(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldEnvironment(0).AtTick(-1));
        }

        /// <summary>Different presentation environments do not change simulation movement, income or capture.</summary>
        [Test]
        public void MatchEnvironmentDoesNotChangeGameplay()
        {
            using var first = new Match(environment: new WorldEnvironment(1729));
            using var second = new Match(environment: new WorldEnvironment(1729, WorldSeason.Winter, WeatherMode.Snow, true));
            for (int tick = 0; tick < 240; tick++) { first.Step(); second.Step(); }
            Assert.That(first.Tick, Is.EqualTo(second.Tick));
            Assert.That(first.Result, Is.EqualTo(second.Result));
            Assert.That(first.UnitCount, Is.EqualTo(second.UnitCount));
            for (int i = 0; i < first.UnitCount; i++)
            {
                Assert.That(first.UnitAt(i).Id, Is.EqualTo(second.UnitAt(i).Id));
                Assert.That(first.UnitAt(i).Position, Is.EqualTo(second.UnitAt(i).Position));
                Assert.That(first.UnitAt(i).Health, Is.EqualTo(second.UnitAt(i).Health));
            }
            for (int faction = 0; faction < 2; faction++)
            {
                Assert.That(first.GetStock(faction).Gold, Is.EqualTo(second.GetStock(faction).Gold));
                Assert.That(first.GetStock(faction).Food, Is.EqualTo(second.GetStock(faction).Food));
            }
            for (int i = 0; i < first.SettlementCount; i++)
                Assert.That(first.SettlementAt(i).Owner, Is.EqualTo(second.SettlementAt(i).Owner));
            Assert.That(second.Environment.AtTick(second.Tick).Weather, Is.EqualTo(WorldWeather.Snow));
        }
    }
}
