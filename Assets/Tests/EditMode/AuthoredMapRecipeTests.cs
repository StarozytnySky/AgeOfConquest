using System;
using System.IO;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class AuthoredMapRecipeTests
    {
        private static AuthoredMapDefinition Definition(string season="spring",int size=8192)
        {
            var rows=new string[16];
            for(int i=0;i<16;i++) rows[i]="................";
            rows[2]="..A.............";
            rows[7]="......v..o......";
            rows[13]=".............B..";
            return new AuthoredMapDefinition { schema=1,size=size,id="fixture-map",name="Own fixture",
                description="Original test layout",season=season,nations=new[]{"Gaul","Roman"},layout=rows };
        }

        [TestCase("spring",WorldSeason.Spring,8192)]
        [TestCase("summer",WorldSeason.Summer,12288)]
        [TestCase("autumn",WorldSeason.Autumn,12288)]
        [TestCase("winter",WorldSeason.Winter,16384)]
        public void ProjectMapCreatesARealLocalMatch(string season,WorldSeason expected,int size)
        {
            var recipe=new AuthoredMapRecipe(Definition(season,size));
            var source=recipe.CreateWorld();
            var assembly=new NativeWorldAssembly(source);
            var scenario=recipe.CreateScenario();
            Assert.That(source.Objects.Count,Is.EqualTo(recipe.ObjectCount));
            Assert.That(assembly.UnknownObjectCount,Is.Zero);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,scenario,out var reviewed,1),Is.Null);
            var plan=recipe.PreparePlan(reviewed);
            Assert.That(plan.IsProjectAuthored,Is.True);
            Assert.That(plan.Season,Is.EqualTo(expected));
            Assert.That(plan.SourceOwnerCodeAt(0),Is.EqualTo(2));
            Assert.That(plan.ExperimentalAccessEnabled,Is.True);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.Environment.Season,Is.EqualTo(expected));
            Assert.That(match.SettlementCount,Is.EqualTo(4));
            Assert.That(match.LivingCount(0),Is.EqualTo(7));
            Assert.That(match.LivingCount(1),Is.EqualTo(7));
            for(int tick=0;tick<5;tick++) match.Step();
            Assert.That(match.NativeNavigation,Is.Not.Null);
        }

        [Test]
        public void WaterFordRemainsTraversableInAuthoredNavigation()
        {
            var definition=Definition();
            for(int y=0;y<16;y++)
            {
                char[] row=definition.layout[y].ToCharArray(); row[8]=y==7?'=':'~'; definition.layout[y]=new string(row);
            }
            var recipe=new AuthoredMapRecipe(definition);
            var assembly=new NativeWorldAssembly(recipe.CreateWorld());
            const int tile=512;
            Assert.That(assembly.IsRuntimeLandBlocked(8*tile+tile/2,7*tile+tile/2),Is.False);
            Assert.That(assembly.IsRuntimeLandBlocked(8*tile+tile/2,6*tile+tile/2),Is.True);
        }

        [Test]
        public void RejectsDisconnectedHomes()
        {
            var definition=Definition();
            for(int y=0;y<16;y++)
            {
                char[] row=definition.layout[y].ToCharArray(); row[8]='~'; definition.layout[y]=new string(row);
            }
            Assert.Throws<InvalidDataException>(()=>new AuthoredMapRecipe(definition));
        }

        [Test]
        public void RejectsUnknownSymbolsAndDuplicateStarts()
        {
            var definition=Definition();
            definition.layout[0]="A...............";
            Assert.Throws<InvalidDataException>(()=>new AuthoredMapRecipe(definition));
            definition.layout[0]="?...............";
            Assert.Throws<InvalidDataException>(()=>new AuthoredMapRecipe(definition));
        }

        [Test]
        public void RecipeDoesNotRetainMutableDefinitionArrays()
        {
            var definition=Definition();
            var recipe=new AuthoredMapRecipe(definition);
            definition.layout[2]="################";
            definition.nations[0]="Invalid";
            Assert.That(recipe.CreateScenario().Players[0].Race,Is.EqualTo("Gaul"));
            Assert.That(recipe.CreateWorld().SettlementCount,Is.EqualTo(4));
        }
    }
}
