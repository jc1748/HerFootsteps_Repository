#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HerFootsteps.Tests
{
    public class ForestEncounterTests
    {
        static T Find<T>() where T : Component => Object.FindAnyObjectByType<T>();
        FirstPersonMotor motor;
        PlayerComposure player;
        HuntController hunt;
        Camera view;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Milestone7B_ForestRefinement.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            motor = Find<FirstPersonMotor>();
            player = motor.GetComponent<PlayerComposure>();
            view = motor.GetComponentInChildren<Camera>();
            hunt = Find<HuntController>();
            hunt.enabled = false;
            hunt.enabled = true;
            Assert.AreEqual(20, hunt.SafeRemaining);
            Assert.AreEqual(5.8f, motor.transform.position.z, .01f);
            Assert.Zero(Find<EvidenceCounter>().Found);
        }

        [UnityTest]
        public IEnumerator CluesAndPressure()
        {
            ScreenCapture.CaptureScreenshot("Logs/NineStart.png");
            yield return null;
            hunt.Tick(19, true);
            Assert.False(hunt.TryRequestHunt(motor.transform.position, "test"));
            hunt.Tick(1, true);
            Assert.AreEqual(HuntState.Exploration, hunt.State);
            var counter = Find<EvidenceCounter>();
            var clues = Object.FindObjectsByType<ClueDiscovery>();
            Assert.AreEqual(clues.Where(c => c.Required).Select(c => c.ClueId).Distinct().Count(), counter.Total);
            var clue = clues.Single(c => c.ClueId == "m7-scarf-fragment-2");
            motor.Teleport(clue.transform.position + Vector3.back * 3);
            motor.Face(0, 20);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.True(clue.GetComponent<EvidenceGlimmer>().glint.enabled);
            ScreenCapture.CaptureScreenshot("Logs/NineClue.png");
            yield return null;
            motor.GetComponent<PlayerFlashlight>().SwitchOff();
            yield return null;
            ScreenCapture.CaptureScreenshot("Logs/NineReflection.png");
            var passive = motor.GetComponent<ComposureRateSource>();
            float before = player.Current;
            passive.Tick(75);
            Assert.AreEqual(before - 63.75f, player.Current, .01f);
            Assert.AreEqual(ComposureState.Low, player.State);
            var feedback = Find<ComposureFeedback>();
            feedback.showMeter = false;
            yield return null;
            Assert.False(feedback.dial.enabled);
            Assert.False(feedback.percent.enabled);
            feedback.debugMode.SetVisible(true);
            yield return null;
            Assert.True(feedback.percent.enabled && feedback.dial.enabled);
            feedback.debugMode.SetVisible(false);
            Assert.Positive(feedback.Severity);
            var inv = motor.GetComponent<PlayerInventory>();
            int quantity = inv.Slots.Sum(s => s.Quantity);
            before = player.Current;
            Assert.True(clue.TryDiscover(player));
            Assert.False(clue.TryDiscover(player));
            Assert.AreEqual(before + 12, player.Current, .01f);
            Assert.True(clues.First(c => !c.Required).TryDiscover(player));
            Assert.AreEqual(1, counter.Found);
            Assert.AreEqual(quantity, inv.Slots.Sum(s => s.Quantity));
            yield return null;
            Assert.False(clue.GetComponent<EvidenceGlimmer>().glint.enabled);
        }

        [UnityTest]
        public IEnumerator LookoutRoundTrip()
        {
            var tower = Find<WatchtowerAccess>();
            hunt.Tick(21, true);
            var actor = motor.GetComponent<PlayerInteractor>();
            motor.Teleport(tower.transform.position + Vector3.forward + Vector3.up * .12f);
            motor.Face(180, 8);
            for (int i = 0; i < 20; i++) motor.Simulate(Vector2.zero, false, .03f);
            var ground = motor.transform.position;
            ScreenCapture.CaptureScreenshot("Logs/NineStairs.png");
            actor.RefreshTarget();
            Assert.AreSame(tower, actor.Target);
            actor.ProcessInteraction(true, true, .02f);
            Assert.True(tower.InTransit);
            yield return new WaitWhile(() => tower.InTransit);
            Assert.True(tower.Aloft && motor.MovementLocked);
            Assert.AreEqual(tower.lookout.position, motor.transform.position);
            ScreenCapture.CaptureScreenshot("Logs/NineTower.png");
            player.Apply(-70, "test");
            float before = player.Current;
            motor.GetComponent<ComposureRateSource>().Tick(10);
            Assert.AreEqual(before, player.Current);
            var recovery = tower.lookout.GetComponent<ComposureRateSource>();
            recovery.Tick(30);
            Assert.AreEqual(before + 16, player.Current, .01f);
            Assert.Zero(recovery.RemainingBudget);
            Assert.False(tower.director.Request(1));
            yield return null;
            actor.RefreshTarget();
            actor.ProcessInteraction(true, true, .02f);
            yield return new WaitWhile(() => tower.InTransit);
            Assert.False(tower.Aloft || motor.MovementLocked);
            Assert.Less(Vector3.Distance(motor.transform.position, ground), .15f);
            Assert.Zero(motor.GetComponent<NoiseExposure>().Current);
            Assert.True(hunt.TryRequestHunt(ground, "test"));
            Assert.False(tower.CanInteract);
        }

        [UnityTest]
        public IEnumerator OffscreenVariantsAndTrail()
        {
            var animal = Find<WildlifePerception>();
            var root = animal.transform;
            var pos = root.position;
            var animator = root.gameObject.AddComponent<Animator>();
            var profile = Object.Instantiate(animal.profile);
            animal.profile = profile;
            profile.bands = new[] { new WildlifeProfile.Band(0, 0,0,0,0,1) };
            motor.Teleport(pos + Vector3.back * 4 + Vector3.up * .1f);
            motor.Face(0, 10);
            var previous = animal.Current;
            typeof(WildlifePerception).GetField("next", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(animal, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(previous, animal.Current);
            motor.Face(180, 0);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(4, animal.Current);
            Assert.IsTrue(animator.isActiveAndEnabled && animator.transform == root);
            Assert.AreEqual(pos, root.position);
            Object.Destroy(profile);
            var obstacle = Object.FindObjectsByType<NoiseObstacle>().OrderByDescending(o => o.transform.position.x).First();
            motor.Teleport(obstacle.transform.position + Vector3.back * 3 + Vector3.up * .1f);
            motor.Face(0, 26);
            yield return null;
            ScreenCapture.CaptureScreenshot("Logs/NineTrail.png");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WildlifeAndSighting()
        {
            var animal = Find<WildlifePerception>();
            Assert.AreEqual(5, animal.variants.Length);
            Assert.IsEmpty(animal.GetComponentsInChildren<Collider>());
            foreach (var band in animal.profile.bands)
                for (int i = 0; i < 5; i++)
                    Assert.AreEqual(band.weights[i], Enumerable.Range(0,100).Count(j =>
                        animal.profile.Select(band.minimum, (j+.5f)/100, 5) == i));
            Assert.True(animal.Current == 0 || animal.Current == 1);
            var sightings = Find<CryptidSightings>();
            var shape = sightings.silhouettes.First();
            var start = shape.position + Vector3.back * 14;
            start.y = Terrain.activeTerrain.SampleHeight(start) + .1f;
            motor.Teleport(start);
            motor.Face(0, 0);
            hunt.Tick(21, true);
            yield return new WaitForSeconds(.4f);
            Assert.AreSame(shape, sightings.Visible);
            Assert.IsEmpty(shape.GetComponentsInChildren<Collider>());
            Assert.False(hunt.Cryptid.enabled);
            ScreenCapture.CaptureScreenshot("Logs/NineWatcher.png");
            yield return null;
            Assert.True(hunt.TryRequestHunt(start, "test"));
            Assert.False(shape.gameObject.activeSelf);
            yield return new WaitForSeconds(.2f);
            Assert.Less(GameObject.Find("Player running").GetComponent<AudioSource>().volume, .65f);
        }
    }
}
#endif
