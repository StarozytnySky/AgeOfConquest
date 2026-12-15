using System.Collections.Generic;
using Aoc.Prototype;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicBattleLayoutTests
    {
        [TestCase(640, 480)]
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        [TestCase(3440, 1440)]
        [TestCase(3840, 2160)]
        public void BarsAndCommandsFit(int width, int height)
        {
            var layout = new ClassicBattleLayout(width, height);
            Assert.That(layout.Top.yMax, Is.LessThan(layout.Bottom.yMin));
            Assert.That(layout.Diagnostics.yMax, Is.LessThan(layout.Bottom.yMin));
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                Rect slot = layout.CommandRect(i);
                Assert.That(slot.xMin, Is.GreaterThanOrEqualTo(0));
                Assert.That(slot.xMax, Is.LessThanOrEqualTo(width));
                Assert.That(layout.HitCommand(slot.center), Is.EqualTo(i));
                Assert.That(layout.Blocks(slot.center, false), Is.True);
                if (i > 0) Assert.That(slot.xMin, Is.GreaterThan(layout.CommandRect(i - 1).xMax));
            }
            Assert.That(layout.HitCommand(layout.Top.center), Is.EqualTo(-1));
            Assert.That(layout.Blocks(new Vector2(width / 2f, height / 2f), false), Is.False);
            Assert.That(layout.Blocks(layout.Diagnostics.center, true), Is.True);
            Assert.That(layout.Blocks(layout.Diagnostics.center, false), Is.False);
            Rect safe = layout.StrategicViewport();
            Assert.That(safe.yMin * height, Is.GreaterThan(layout.Bottom.height));
            Assert.That(safe.yMax * height, Is.LessThan(height - layout.Top.height));
        }

        /// <summary>Preserve source dimensions while centering the whole empty-menu group at every aspect ratio.</summary>
        [TestCase(640, 480, false)]
        [TestCase(1049, 590, false)]
        [TestCase(1599, 1199, true)]
        [TestCase(1024, 768, false)]
        [TestCase(1024, 768, true)]
        [TestCase(1920, 1080, true)]
        [TestCase(2560, 1440, false)]
        [TestCase(3440, 1440, true)]
        [TestCase(3840, 2160, false)]
        public void NativeEmptyMenuUsesSourceGeometry(int width, int height, bool roman)
        {
            var layout = new ClassicBattleLayout(width, height, true, roman);
            Rect first = layout.NativeEmptyCommandRect(0);
            Rect last = layout.NativeEmptyCommandRect(ClassicBattleLayout.NativeEmptyCommandCount - 1);
            Assert.That((first.xMin + last.xMax) * .5f, Is.EqualTo(width * .5f).Within(.001f));
            Assert.That(first.xMin, Is.EqualTo(width - last.xMax).Within(.001f));
            Assert.That(first.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(layout.NativeEmptyCommandRect(4).center.x, Is.EqualTo(width * .5f).Within(.001f));
            Assert.That(layout.HitNativeEmptyCommand(new Vector2(first.xMin * .5f, first.center.y)), Is.EqualTo(-1));
            Assert.That(layout.HitNativeEmptyCommand(new Vector2((last.xMax + width) * .5f, last.center.y)), Is.EqualTo(-1));
            for (int i = 0; i < ClassicBattleLayout.NativeEmptyCommandCount; i++)
            {
                Rect slot = layout.NativeEmptyCommandRect(i);
                Assert.That((slot.x - first.x) / layout.Scale, Is.EqualTo(i * 71).Within(.001f));
                Assert.That((slot.y - layout.Bottom.y) / layout.Scale, Is.EqualTo(1).Within(.001f));
                Assert.That(slot.width / layout.Scale, Is.EqualTo(51).Within(.001f));
                Assert.That(slot.height / layout.Scale, Is.EqualTo(51).Within(.001f));
                Assert.That(slot.xMax, Is.LessThanOrEqualTo(width));
                Assert.That(slot.yMax, Is.LessThanOrEqualTo(height));
                Assert.That(layout.HitNativeEmptyCommand(slot.center), Is.EqualTo(i));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.xMin, slot.center.y)), Is.EqualTo(i));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.xMax, slot.center.y)), Is.EqualTo(-1));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.center.x, slot.yMin)), Is.EqualTo(i));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.center.x, slot.yMax)), Is.EqualTo(-1));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.xMax + 10 * layout.Scale, slot.center.y)), Is.EqualTo(-1));
                Assert.That(layout.HitNativeEmptyCommand(new Vector2(slot.center.x, layout.Top.center.y)), Is.EqualTo(-1));
                // The contextual command strip is deliberately unchanged.
                float contextualWidth = width / (float)ClassicBattleLayout.CommandCount;
                Assert.That(layout.CommandRect(i).x, Is.EqualTo(i * contextualWidth + 2 * layout.Scale).Within(.001f));
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void NativeEmptyMenuDoesNotDispatchUnsupportedCommands(bool frontend, bool diplomacy)
        {
            for (int i = 0; i < ClassicBattleLayout.NativeEmptyCommandCount; i++)
                Assert.That(PrototypeView.NativeEmptyCommandAvailable(i, frontend, diplomacy),
                    Is.EqualTo(i == 1 && diplomacy || i == 6 && frontend || i == 8));
        }

        [Test]
        public void NativeFormationButtonsPreserveExplicitSourceOrder()
        {
            Assert.That(PrototypeView.FormationCommand(0), Is.EqualTo(Aoc.Simulation.HeroFormation.Line));
            Assert.That(PrototypeView.FormationCommand(1), Is.EqualTo(Aoc.Simulation.HeroFormation.Block));
            Assert.That(PrototypeView.FormationCommand(2), Is.EqualTo(Aoc.Simulation.HeroFormation.HorseWings));
            Assert.That(PrototypeView.FormationCommand(3), Is.EqualTo(Aoc.Simulation.HeroFormation.RangedWings));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => PrototypeView.FormationCommand(4));
        }

        [Test]
        public void NativeEmptyMenuCannotReuseContextualButtonPress()
        {
            var capture = new ClassicCommandPress();
            var selection = new List<int>();
            capture.Capture((-1, -1, -1, 0, 7, 0), selection);
            Assert.That(capture.Matches((-1, -1, -1, 0, 6, 0), selection), Is.False);
            Assert.That(capture.Matches((-1, -1, -1, 0, 7, 0), selection), Is.True);
            Assert.That(capture.Matches((-1, -1, -1, 0, 22, 0), selection), Is.False);
        }

        [Test]
        public void CancelPendingTargetClearsLocalModesAndIsIdempotent()
        {
            var obj = new GameObject("Local targeting test");
            try
            {
                var view = obj.AddComponent<PrototypeView>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var type = typeof(PrototypeView);
                var scout = type.GetField("pendingScoutSite", flags);
                var learn = type.GetField("pendingLearn", flags);
                var item = type.GetField("pendingItemHero", flags);
                scout.SetValue(view, 8);
                learn.SetValue(view, true);
                item.SetValue(view, 2);
                Assert.That(view.TryCancelHudTarget(), Is.True);
                Assert.That(scout.GetValue(view), Is.EqualTo(-1));
                Assert.That(learn.GetValue(view), Is.EqualTo(false));
                Assert.That(item.GetValue(view), Is.EqualTo(-1));
                Assert.That(view.TryCancelHudTarget(), Is.False);
            }
            finally { Object.DestroyImmediate(obj); }
        }

        /// <summary>Keep short picks out of HUD and preserve intentional clamped marquee selection.</summary>
        [TestCase(3, 3, true, false, true)]
        [TestCase(3, 3, true, true, false)]
        [TestCase(3, 3, false, false, false)]
        [TestCase(100, 4, true, true, false)]
        [TestCase(100, 40, false, false, true)]
        [TestCase(8, 8, true, true, true)]
        public void SelectionReleaseRespectsHudAndClamping(int rawX, int clampedX, bool inside, bool hud, bool accepted)
        {
            Assert.That(ClassicBattleLayout.AcceptSelectionRelease(Vector2.zero, new Vector2(rawX,0),
                new Vector2(clampedX,0),inside,hud),Is.EqualTo(accepted));
        }

        /// <summary>Focus changes invalidate both minimap and world pointer gestures before input resumes.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void FocusChangeClearsPointerCapture(bool focused)
        {
            var obj = new GameObject("Focus capture test");
            try
            {
                var view = obj.AddComponent<PrototypeView>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var type = typeof(PrototypeView);
                foreach (string field in new[] { "dragging", "minimapDrag" })
                    type.GetField(field,flags).SetValue(view,true);
                type.GetField("armedCommand",flags).SetValue(view,3);
                type.GetField("tooltipCommand",flags).SetValue(view,3);
                type.GetMethod("OnApplicationFocus",flags).Invoke(view,new object[] { focused });
                foreach (string field in new[] { "dragging", "minimapDrag" })
                    Assert.That(type.GetField(field,flags).GetValue(view),Is.False);
                Assert.That(type.GetField("armedCommand",flags).GetValue(view),Is.EqualTo(-1));
                Assert.That(type.GetField("tooltipCommand",flags).GetValue(view),Is.EqualTo(-1));
            }
            finally { Object.DestroyImmediate(obj); }
        }

        [Test]
        public void ScreenPointUsesBottomLeftOrigin()
        {
            var layout = new ClassicBattleLayout(1024, 768);
            Assert.That(layout.PanelPoint(new Vector2(30, 750)), Is.EqualTo(new Vector2(30, 18)));
        }

        [Test]
        public void CommandGapsDoNotDispatch()
        {
            var layout = new ClassicBattleLayout(1024, 768);
            Assert.That(layout.HitCommand(new Vector2(0, layout.Bottom.center.y)), Is.EqualTo(-1));
            Assert.That(layout.HitCommand(new Vector2(1024f / ClassicBattleLayout.CommandCount, layout.Bottom.center.y)), Is.EqualTo(-1));
        }

        /// <summary>Do not reinterpret an armed command when a selected hero or page changes before release.</summary>
        [Test]
        public void ContextualPressRequiresSameSelectionAndMeaning()
        {
            var capture = new ClassicCommandPress();
            var selection = new List<int> { 2, 9 };
            var context = (-1, -1, 2, 0, 3, 0);
            capture.Capture(context, selection);
            Assert.That(capture.Matches(context, selection), Is.True);
            Assert.That(capture.Matches((-1, -1, -1, 0, 6, 0), selection), Is.False);
            Assert.That(capture.Matches((-1, -1, 2, 1, 3, 0), selection), Is.False);
            selection.RemoveAt(0);
            Assert.That(capture.Matches(context, selection), Is.False);
            selection.Insert(0, 2);
            Assert.That(capture.Matches(context, selection), Is.True);
            selection[0] = 3;
            Assert.That(capture.Matches(context, selection), Is.False);
        }

        [Test]
        public void GroupsUseStableIdsAndDiscardCasualties()
        {
            var groups = new ClassicControlGroups();
            var selection = new List<int> { 2, 9, 100 };
            groups.Store(0, selection);
            selection.Clear(); selection.Add(7);
            groups.Recall(0, selection, id => id != 9);
            CollectionAssert.AreEqual(new[] { 2, 100 }, selection);
            groups.Recall(0, selection, id => true);
            CollectionAssert.AreEqual(new[] { 2, 100 }, selection);
        }

        [Test]
        public void GroupsReplaceAndClearBetweenMatches()
        {
            var groups = new ClassicControlGroups();
            var selection = new List<int> { 1, 2 };
            groups.Store(8, selection);
            groups.Store(8, new[] { 8 });
            groups.Recall(8, selection, id => true);
            CollectionAssert.AreEqual(new[] { 8 }, selection);
            groups.Clear();
            groups.Recall(8, selection, id => true);
            Assert.That(selection, Is.Empty);
        }

        /// <summary>Measure symmetric projected axes on matched render targets rather than the Game View aspect.</summary>
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        public void ProjectionMeasuresEqualAxesAtDefaultYaw(int width, int height)
        {
            var go = new GameObject("Capture projection test");
            var target = new RenderTexture(width, height, 0);
            var camera = go.AddComponent<Camera>();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var rig = new ClassicCameraRig(new Rect(-48, -32, 96, 64), Vector3.zero);
                rig.Apply(camera);
                Vector2 x = ClassicVisualCapture.ProjectAxis(camera, rig.Focus, Vector3.right);
                Vector2 z = ClassicVisualCapture.ProjectAxis(camera, rig.Focus, Vector3.forward);
                Assert.That(x.magnitude, Is.EqualTo(z.magnitude).Within(.01f));
                Assert.That(x.x, Is.GreaterThan(0));
                Assert.That(z.x, Is.LessThan(0));
                Assert.That(Mathf.Abs(x.y / x.x), Is.EqualTo(Mathf.Sin(45 * Mathf.Deg2Rad)).Within(.002f));
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>Reserve navigation only on overflow and clamp pages after release or a resolution change.</summary>
        [TestCase(0,4,8,4,0)]
        [TestCase(4,4,8,4,0)]
        [TestCase(5,4,8,3,1)]
        [TestCase(10,4,8,3,3)]
        [TestCase(10,6,8,5,1)]
        [TestCase(10,4,-1,3,0)]
        [TestCase(10,0,8,0,0)]
        public void HolderPages(int count,int slots,int requested,int size,int page)
        {
            Assert.That(ClassicBattleLayout.HolderPageSize(count,slots),Is.EqualTo(size));
            Assert.That(ClassicBattleLayout.HolderPage(count,slots,requested),Is.EqualTo(page));
        }

        /// <summary>Hidden commands never reserve space or receive a hit; visible semantic IDs stay stable.</summary>
        [TestCase(640, 480, 0x4AF)]
        [TestCase(1024, 768, 0x7FF)]
        [TestCase(1600, 1200, 0x040)]
        [TestCase(1920, 1080, 0x0FF)]
        [TestCase(3440, 1440, 0x4F0)]
        public void NativeContextCommandsCenterAndHitVisibleIds(int width, int height, int mask)
        {
            var layout = new ClassicBattleLayout(width, height, true);
            Rect first = default, previous = default;
            bool seen = false;
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                Rect slot = layout.NativeContextCommandRect(i, mask);
                if ((mask & (1 << i)) == 0)
                {
                    Assert.That(slot, Is.EqualTo(default(Rect)));
                    continue;
                }
                Assert.That(slot.width / layout.Scale, Is.EqualTo(51).Within(.001f));
                Assert.That(slot.height / layout.Scale, Is.EqualTo(51).Within(.001f));
                Assert.That(layout.HitNativeContextCommand(slot.center, mask), Is.EqualTo(i));
                Assert.That(layout.HitNativeContextCommand(new Vector2(slot.center.x, layout.Top.center.y), mask), Is.EqualTo(-1));
                if (!seen) first = slot;
                else
                {
                    Assert.That(slot.xMin, Is.GreaterThan(previous.xMax));
                    Assert.That(layout.HitNativeContextCommand(new Vector2((previous.xMax + slot.xMin) * .5f, slot.center.y), mask), Is.EqualTo(-1));
                }
                seen = true;
                previous = slot;
            }
            Assert.That((first.xMin + previous.xMax) * .5f, Is.EqualTo(width * .5f).Within(.01f));
            Assert.That(first.xMin, Is.GreaterThanOrEqualTo(0));
            Assert.That(previous.xMax, Is.LessThanOrEqualTo(width));
            Assert.That(layout.HitNativeContextCommand(layout.Bottom.center, 0), Is.EqualTo(-1));
        }

        /// <summary>Feedback does not cover the map client or the developer panel, at either aspect.</summary>
        [TestCase(640, 480, false, false)]
        [TestCase(1024, 768, true, false)]
        [TestCase(1920, 1080, false, true)]
        [TestCase(3440, 1440, true, true)]
        public void NativeStatusReservesFloatingPanels(int width, int height, bool map, bool diagnostics)
        {
            var layout = new ClassicBattleLayout(width, height, true);
            Rect status = layout.ContextStatus(map, diagnostics);
            Assert.That(status.width, Is.GreaterThan(0));
            Assert.That(status.height, Is.EqualTo(layout.HeroStatus.height).Within(.001f));
            Assert.That(status.xMin, Is.EqualTo(layout.HeroStatus.xMin).Within(.001f));
            if (map) Assert.That(status.Overlaps(layout.ExpandedMinimap), Is.False);
            if (diagnostics) Assert.That(status.Overlaps(layout.Diagnostics), Is.False);
            if (!map && !diagnostics) Assert.That(status, Is.EqualTo(layout.HeroStatus));
        }

        /// <summary>Developer-only buttons are hidden in normal Classic play without hiding gameplay commands.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void NativeDeveloperCommandsRequireDiagnostics(bool diagnostics)
        {
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
                Assert.That(PrototypeView.NativeUtilityVisible(i, diagnostics), Is.EqualTo(diagnostics ||
                    i != (int)BattleCommand.Diagnostics && i != (int)BattleCommand.Capture));
        }

        /// <summary>Local target hints reflect the actual right-click intent and disappear after cancellation.</summary>
        [Test]
        public void NativeTargetHintClearsWithLocalCancellation()
        {
            var go = new GameObject("Target hint test");
            try
            {
                var view = go.AddComponent<PrototypeView>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var type = typeof(PrototypeView);
                type.GetField("pendingCatapult", flags).SetValue(view, true);
                var hint = type.GetMethod("PendingTargetHint", flags);
                Assert.That(hint.Invoke(view, null), Is.Not.Null);
                Assert.That(view.TryCancelHudTarget(), Is.True);
                Assert.That(hint.Invoke(view, null), Is.Null);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(1024,768,2)]
        [TestCase(1920,1080,7)]
        [TestCase(3440,1440,9)]
        [TestCase(640,480,14)]
        public void BuildingCommandsAreCenteredAndDisjoint(int width,int height,int count)
        {
            var layout = new ClassicBattleLayout(width,height,true,true);
            Rect first=layout.BuildingCommandRect(0,count), last=layout.BuildingCommandRect(count-1,count);
            Assert.That((first.xMin+last.xMax)*.5f,Is.EqualTo(width*.5f).Within(.01f));
            Assert.That(first.xMin,Is.GreaterThanOrEqualTo(0));
            Assert.That(last.xMax,Is.LessThanOrEqualTo(width));
            for(int i=1;i<count;i++)
                Assert.That(layout.BuildingCommandRect(i-1,count).xMax,Is.LessThan(layout.BuildingCommandRect(i,count).xMin));
            Assert.That(first.yMin,Is.GreaterThanOrEqualTo(layout.Bottom.yMin));
            Assert.That(last.yMax,Is.LessThanOrEqualTo(layout.Bottom.yMax));
        }

        [Test]
        public void BuildingPickUsesWholeProjectedBodyRatherThanLabel()
        {
            var go=new GameObject("Building hit test camera");
            var camera=go.AddComponent<Camera>();
            var target=new RenderTexture(1024,768,0);
            try
            {
                camera.targetTexture=target; camera.orthographic=true; camera.orthographicSize=8;
                camera.transform.position=new Vector3(0,0,-10);
                var matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(4,6,1));
                Vector3 roof=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(.35f,.7f,0)));
                Vector3 outside=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(.6f,.7f,0)));
                Assert.That(ClassicSettlementRenderer.HitBuildingCard(camera,matrix,roof,out _),Is.True);
                Assert.That(ClassicSettlementRenderer.HitBuildingCard(camera,matrix,outside,out _),Is.False);
            }
            finally
            {
                camera.targetTexture=null; Object.DestroyImmediate(go); Object.DestroyImmediate(target);
            }
        }

        /// <summary>Transparent sprite corners and holes are not selectable; opaque pixels remain clickable.</summary>
        [Test]
        public void BuildingHitMaskRejectsTransparentTexels()
        {
            var pixels=new Color32[4];
            pixels[1]=new Color32(255,255,255,114);
            pixels[2]=new Color32(255,255,255,115);
            pixels[3]=new Color32(255,255,255,254);
            var mask=new ClassicBuildingHitMask(2,2,pixels);
            var frame=new Vector4(.25f,.25f,.5f,.5f);
            Assert.That(mask.Contains(frame,new Vector2(.1f,.1f)),Is.False);
            Assert.That(mask.Contains(frame,new Vector2(.9f,.1f)),Is.False);
            Assert.That(mask.Contains(frame,new Vector2(.1f,.9f)),Is.True);
            Assert.That(mask.Contains(frame,new Vector2(.9f,.9f)),Is.True);
            var go=new GameObject("Masked building camera");
            var camera=go.AddComponent<Camera>();
            var target=new RenderTexture(1024,768,0);
            try
            {
                camera.targetTexture=target; camera.orthographic=true; camera.orthographicSize=8;
                camera.transform.position=new Vector3(0,0,-10);
                var matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(4,6,1));
                Vector3 transparent=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(-.25f,0f,0)));
                Vector3 opaque=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(-.25f,.65f,0)));
                Assert.That(ClassicSettlementRenderer.HitBuildingCard(camera,matrix,transparent,mask,frame,out _),Is.False);
                Assert.That(ClassicSettlementRenderer.HitBuildingCard(camera,matrix,opaque,mask,frame,out _),Is.True);
            }
            finally
            {
                camera.targetTexture=null; Object.DestroyImmediate(go); Object.DestroyImmediate(target);
            }
        }

        [TestCase(Aoc.Simulation.SettlementService.Barracks,Aoc.Simulation.ClassicUnitClass.RHastatus,true)]
        [TestCase(Aoc.Simulation.SettlementService.Blacksmith,Aoc.Simulation.ClassicUnitClass.RHastatus,false)]
        [TestCase(Aoc.Simulation.SettlementService.Religion,Aoc.Simulation.ClassicUnitClass.RPriest,true)]
        [TestCase(Aoc.Simulation.SettlementService.Arena,Aoc.Simulation.ClassicUnitClass.Hero,true)]
        [TestCase(Aoc.Simulation.SettlementService.Tavern,Aoc.Simulation.ClassicUnitClass.Peasant,true)]
        [TestCase(Aoc.Simulation.SettlementService.Tavern,Aoc.Simulation.ClassicUnitClass.Wagon,false)]
        public void RecruitmentBelongsToTheSourceService(Aoc.Simulation.SettlementService service,Aoc.Simulation.ClassicUnitClass unit,bool expected)
        {
            Assert.That(PrototypeView.ServiceOwnsRecruitment(service,unit),Is.EqualTo(expected));
        }

        /// <summary>All paid orders fit on one strip and remain individually clickable.</summary>
        [TestCase(640,480)]
        [TestCase(1049,590)]
        [TestCase(1920,1080)]
        public void CompressedRecruitmentQueueHasNoPages(int width,int height)
        {
            var layout = new ClassicBattleLayout(width,height,true);
            for (int count=1;count<=16;count++)
            for (int i=0;i<count;i++)
            {
                Rect rect=layout.NativeRecruitmentSlot(i,count);
                Assert.That(rect.width,Is.GreaterThan(0));
                Assert.That(rect.xMax,Is.LessThanOrEqualTo(width));
                Assert.That(layout.HitNativeRecruitment(rect.center,count),Is.EqualTo(i));
                Assert.That(layout.HitNativeRecruitment(new Vector2(rect.xMax,rect.center.y),count),Is.EqualTo(-1));
                if (i>0) Assert.That(rect.xMin,Is.GreaterThan(layout.NativeRecruitmentSlot(i-1,count).xMax));
            }
        }

        /// <summary>Full visible cards accept upper-body and foot clicks; a small margin never beats the body.</summary>
        [Test]
        public void UnitPickingUsesRenderedBodyAndTolerance()
        {
            var body=new Rect(100,50,24,64);
            Assert.That(ClassicBattleLayout.UnitBodyPickDistance(body,new Vector2(112,110)),Is.LessThan(1000000f));
            Assert.That(ClassicBattleLayout.UnitBodyPickDistance(body,new Vector2(112,52)),Is.LessThan(1000000f));
            Assert.That(ClassicBattleLayout.UnitBodyPickDistance(body,new Vector2(98,80)),Is.GreaterThan(1000000f));
            Assert.That(float.IsPositiveInfinity(ClassicBattleLayout.UnitBodyPickDistance(body,new Vector2(85,80))),Is.True);
        }

        /// <summary>Canonical RGBA and alpha-only atlas masks agree on transparent body pixels.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void RuinRawAtlasHitMaskUsesAlpha(bool singleChannel)
        {
            byte[] alpha={0,114,115,254};
            byte[] pixels=singleChannel?alpha:new byte[]{255,255,255,0,255,255,255,114,255,255,255,115,255,255,255,254};
            var mask=new ClassicBuildingHitMask(2,2,pixels,singleChannel);
            var frame=new Vector4(.25f,.25f,.5f,.5f);
            Assert.That(mask.Contains(frame,new Vector2(.1f,.1f)),Is.False);
            Assert.That(mask.Contains(frame,new Vector2(.9f,.1f)),Is.False);
            Assert.That(mask.Contains(frame,new Vector2(.1f,.9f)),Is.True);
            Assert.That(mask.Contains(frame,new Vector2(.9f,.9f)),Is.True);
        }

        [Test]
        public void EveryCommandHasAnOriginalIcon()
        {
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                var texture = Resources.Load<Texture2D>("AocBattleIcons/" + (BattleCommand)i);
                Assert.That(texture, Is.Not.Null);
                Assert.That(texture.width, Is.EqualTo(64));
                Assert.That(texture.height, Is.EqualTo(64));
            }
        }
    }
}
