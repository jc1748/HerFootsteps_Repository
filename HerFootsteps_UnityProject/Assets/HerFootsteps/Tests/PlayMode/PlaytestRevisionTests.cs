#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HerFootsteps.Tests
{
    public sealed class PlaytestRevisionTests
    {
        const string Scene = "Assets/Scenes/Milestone7B_ForestRefinement.unity";
        [UnityTest]
        public IEnumerator SprintReleaseOnCurrentTerrain()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single)); yield return null;
            var motor=Object.FindAnyObjectByType<FirstPersonMotor>(); motor.enabled=false;
            foreach(var rate in Object.FindObjectsByType<ComposureRateSource>(FindObjectsSortMode.None)) rate.enabled=false;
            var terrain=Object.FindAnyObjectByType<Terrain>(); float worst=0;
            var points=Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None).SelectMany(r=>r.GetComponentsInChildren<Transform>().Skip(1)).ToArray();
            foreach(var node in points)
            {
                var p=node.position; p.y=terrain.SampleHeight(p)+terrain.transform.position.y+.12f;
                motor.Teleport(p); Physics.SyncTransforms();
                for(int round=0;round<4;round++)
                {
                    var movement=round%2==0?Vector2.up:Vector2.right;
                    for(int i=0;i<20;i++) motor.Simulate(movement,true,1f/60);
                    var start=motor.transform.position;
                    for(int i=0;i<120;i++) motor.Simulate(Vector2.zero,false,1f/60);
                    var delta=motor.transform.position-start; delta.y=0; worst=Mathf.Max(worst,delta.magnitude);
                }
            }
            Debug.Log($"CURRENT TERRAIN release drift {worst:F6}m across {points.Length} route nodes, four sprint/direction cycles each");
            Assert.That(worst,Is.LessThan(.03f));
        }
        [UnityTest]
        public IEnumerator ExposureAcrossThreeSceneRestarts()
        {
            var noise=AssetDatabase.LoadAssetAtPath<NoiseChannel>("Assets/HerFootsteps/Settings/PrototypeNoise.asset");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single)); yield return null;
            for(int restart=0;restart<3;restart++)
            {
                var motor=Object.FindAnyObjectByType<FirstPersonMotor>();motor.enabled=false;
                var hunt=Object.FindAnyObjectByType<HuntController>();var exposure=motor.GetComponent<NoiseExposure>();
                Assert.That(hunt.State,Is.EqualTo(HuntState.SafePeriod));Assert.That(exposure.Locked,Is.False);Assert.That(exposure.Current,Is.Zero);
                noise.Emit(NoiseKind.Environment,motor.transform.position,1,20,motor.gameObject,motor.gameObject);
                Assert.That(exposure.Current,Is.Zero,"Safe period suppresses exposure");
                hunt.Tick(61,true);
                noise.Emit(NoiseKind.Environment,motor.transform.position,1,20,motor.gameObject,motor.gameObject);
                Assert.That(exposure.Current,Is.EqualTo(20).Within(.01f),"Exactly one subscription after reload "+restart);
                noise.Emit(NoiseKind.Scream,motor.transform.position,1,20,motor.gameObject,motor.gameObject);
                Assert.That(hunt.State,Is.EqualTo(HuntState.Warning));Assert.That(exposure.Locked,Is.True);
                hunt.enabled=false;hunt.enabled=true;
                Assert.That(exposure.Locked,Is.False,"Re-enabling HuntController must invalidate the prior exposure lock");
                Assert.That(exposure.Current,Is.Zero,"Reset transition must notify exposure subscribers");
                hunt.Tick(61,true);noise.Emit(NoiseKind.Environment,motor.transform.position,1,20,motor.gameObject,motor.gameObject);
                Assert.That(exposure.Current,Is.EqualTo(20).Within(.01));
                // Exercise the real capture UI/restart path, including time/audio restoration.
                typeof(HuntController).GetMethod("Transition",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(hunt,new object[]{HuntState.Failed});
                Assert.That(Time.timeScale,Is.Zero);Assert.That(AudioListener.pause,Is.True);
                Object.FindAnyObjectByType<HuntPresentation>().Restart();
                while(motor!=null)yield return null;yield return null;
                Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(AudioListener.pause,Is.False);
            }
        }
        [TearDown] public void RestoreTime(){Time.timeScale=1;AudioListener.pause=false;}
    }
}
#endif
