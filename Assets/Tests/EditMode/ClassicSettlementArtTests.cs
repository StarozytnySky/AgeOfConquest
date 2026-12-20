using System.Collections.Generic;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate the founding-style identity and settlement atlas contract independently of capture rules.</summary>
    public sealed class ClassicSettlementArtTests
    {
        [Test]
        public void OverviewOutlineFollowsOnlyTheSelectedAtlasCrop()
        {
            var pixels = new Color32[8*4];
            for (int y=0;y<4;y++)
                for (int x=0;x<8;x++)
                    if (x==1 || x>=4) pixels[y*8+x]=new Color32(255,255,255,255);
            var mask = new ClassicBuildingHitMask(8,4,pixels);
            var field = RetainedBattleHud.OverviewDistances(mask,new Rect(0,0,.5f,1),1);
            Assert.That(field[32*64+25], Is.Zero);
            Assert.That(field[32*64+32], Is.EqualTo(3));
            Assert.That(field[32*64+55], Is.GreaterThan(17));
            Assert.That(field[0], Is.GreaterThan(17));
        }

        /// <summary>Home settlements keep their founding nation; neutral sites use stable ID parity.</summary>
        [TestCase(1,0,0)]
        [TestCase(2,1,1)]
        [TestCase(12,-1,0)]
        [TestCase(13,-1,1)]
        public void FoundingStyleIsStable(int id,int home,int expected) =>
            Assert.That(ClassicSettlementRenderer.FoundingNation(id,home),Is.EqualTo(expected));

        /// <summary>All six style/kind cells are unique and do not sample neighboring tiles.</summary>
        [Test]
        public void FramesAreDisjoint()
        {
            var cells = new HashSet<Vector2Int>();
            for (int nation=0;nation<2;nation++)
                for(int kind=0;kind<3;kind++)
                {
                    Vector4 uv=ClassicSettlementRenderer.Frame((SettlementKind)kind,nation);
                    float x=uv.x*ClassicSettlementRenderer.AtlasWidth;
                    float y=uv.y*ClassicSettlementRenderer.AtlasHeight;
                    int col=Mathf.FloorToInt(x/ClassicSettlementRenderer.Cell);
                    int row=Mathf.FloorToInt(y/ClassicSettlementRenderer.Cell);
                    Assert.That(cells.Add(new Vector2Int(col,row)),Is.True);
                    Assert.That(x+uv.z*ClassicSettlementRenderer.AtlasWidth,Is.LessThan((col+1)*ClassicSettlementRenderer.Cell));
                    Assert.That(y+uv.w*ClassicSettlementRenderer.AtlasHeight,Is.LessThan((row+1)*ClassicSettlementRenderer.Cell));
                }
            Assert.That(cells.Count,Is.EqualTo(6));
        }

        /// <summary>The atlas must remain available at its authored resolution in Resources.</summary>
        [Test]
        public void AtlasIsAvailable()
        {
            var atlas=Resources.Load<Texture2D>("AocClassicSettlements");
            Assert.That(atlas,Is.Not.Null);
            Assert.That(atlas.width,Is.EqualTo(ClassicSettlementRenderer.AtlasWidth));
            Assert.That(atlas.height,Is.EqualTo(ClassicSettlementRenderer.AtlasHeight));
            Assert.That(atlas.mipmapCount,Is.EqualTo(1));
        }

        /// <summary>Check the forward ground anchor and projected label for every settlement size.</summary>
        [TestCase(SettlementKind.Village)]
        [TestCase(SettlementKind.Fortress)]
        [TestCase(SettlementKind.City)]
        public void LabelsRemainAboveCards(SettlementKind kind)
        {
            var go=new GameObject("Settlement card calibration");
            try
            {
                var camera=go.AddComponent<Camera>();
                camera.orthographic=true;
                camera.orthographicSize=18f;
                camera.transform.rotation=Quaternion.Euler(45,45,0);
                camera.transform.position=-camera.transform.forward*60f;
                var center=new Vector3(3,2,4);
                Vector3 anchor=ClassicSettlementRenderer.Anchor(center,kind,camera);
                Vector3 label=ClassicSettlementRenderer.LabelAnchor(center,kind,camera);
                Assert.That(anchor.y,Is.EqualTo(center.y+.08f).Within(.0001f));
                Assert.That(camera.WorldToViewportPoint(label).y,Is.GreaterThan(camera.WorldToViewportPoint(center).y));
                Assert.That(Vector3.Dot(anchor-center,camera.transform.forward),Is.LessThan(0));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
