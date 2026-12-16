using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class AuthoredMapResourceTests
    {
        [Test]
        public void AllBundledMapsPassSourceAndScenarioAdmission()
        {
            var assets=Resources.LoadAll<TextAsset>("AocCustomMaps");
            Assert.That(assets.Length,Is.EqualTo(9));
            foreach(var asset in assets)
            {
                var recipe=new AuthoredMapRecipe(JsonUtility.FromJson<AuthoredMapDefinition>(asset.text));
                var assembly=new NativeWorldAssembly(recipe.CreateWorld());
                var scenario=recipe.CreateScenario();
                Assert.That(assembly.UnknownObjectCount,Is.Zero,asset.name);
                for(int slot=0;slot<recipe.PlayerCount;slot++)
                {
                    Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,scenario,out var plan,slot),Is.Null,asset.name);
                    var custom=recipe.PreparePlan(plan);
                    Assert.That(custom.SourceOwnerCodeAt(0),Is.EqualTo(slot+1),asset.name);
                }
                // Actually initialize each default map, not a random substitute.
                Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,scenario,out var initial),Is.Null,asset.name);
                using var match=Match.CreateAuthored(recipe.PreparePlan(initial));
                Assert.That(match.SettlementCount,Is.EqualTo(recipe.SettlementCount),asset.name);
                for(int faction=0;faction<recipe.PlayerCount;faction++)
                    Assert.That(match.LivingCount(faction),Is.EqualTo(7),asset.name);
                Assert.That(match.NativeNavigation,Is.Not.Null,asset.name);
                match.Step();
            }
        }
    }
}
