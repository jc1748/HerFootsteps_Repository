#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace HerFootsteps.Tests
{
    public sealed class SurvivalFeatureTests
    {
        const string Scene="Assets/Scenes/Milestone7B_ForestRefinement.unity";
        static void Set(Object o,string field,float value){var s=new SerializedObject(o);s.FindProperty(field).floatValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        static void Bool(Object o,string field,bool value){var s=new SerializedObject(o);s.FindProperty(field).boolValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        static T Ref<T>(Object o,string field)where T:Object=>new SerializedObject(o).FindProperty(field).objectReferenceValue as T;
        static void Stabilize()
        {
            Object.FindAnyObjectByType<FirstPersonMotor>().enabled=false;
            var director=Object.FindAnyObjectByType<HallucinationDirector>();director.enabled=false;
            foreach(var rate in Object.FindObjectsByType<ComposureRateSource>(FindObjectsSortMode.None))rate.enabled=false;
        }
        [UnityTest] public IEnumerator ReleasingSprintStopsPhysicalTravel()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Milestone7B_ForestRefinement.unity",new LoadSceneParameters(LoadSceneMode.Single));
            var motor=Object.FindAnyObjectByType<FirstPersonMotor>();
            motor.Configure(null,motor.GetComponentInChildren<Camera>().transform);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position=new Vector3(0,99.5f,0);
            floor.transform.localScale=new Vector3(40,1,40);
            motor.Teleport(new Vector3(0,100.2f,0));
            Physics.SyncTransforms();
            var tick=new WaitForFixedUpdate();
            for(int i=0;i<20;i++){motor.Simulate(Vector2.zero,false,Time.fixedDeltaTime);yield return tick;}
            Assert.IsTrue(motor.GetComponent<CharacterController>().isGrounded);
            var beforeYaw=motor.transform.forward;
            motor.ApplyLook(new Vector2(100,0));
            Assert.Greater(Vector3.Angle(beforeYaw,motor.transform.forward),5);
            motor.ApplyLook(new Vector2(-100,0));
            Assert.Less(Vector3.Angle(beforeYaw,motor.transform.forward),.1f);
            Vector3 start=motor.transform.position;
            for(int i=0;i<12;i++){motor.Simulate(Vector2.up,true,Time.fixedDeltaTime);yield return tick;}
            Assert.Greater(Vector3.Distance(start,motor.transform.position),.2f);
            var loop=GameObject.Find("Player running").GetComponent<AudioSource>();
            Assert.IsTrue(loop.isPlaying);
            Assert.AreEqual(.95f, loop.volume, .001f);
            for(int i=0;i<3;i++){motor.Simulate(Vector2.zero,false,Time.fixedDeltaTime);yield return tick;}
            Assert.IsFalse(loop.isPlaying);
            Vector3 stop=motor.transform.position;
            for(int i=0;i<15;i++){motor.Simulate(Vector2.zero,false,Time.fixedDeltaTime);yield return tick;}
            Assert.Less(Vector3.ProjectOnPlane(motor.transform.position-stop,Vector3.up).magnitude,.04f);
            var steps=GameObject.Find("Player steps").GetComponent<AudioSource>();
            for(int i=0;i<70 && steps.clip==null;i++){motor.Simulate(Vector2.up,false,Time.fixedDeltaTime);yield return tick;}
            Assert.IsNotNull(steps.clip, $"Walked {Vector3.Distance(stop,motor.transform.position):F2} metres");
            Assert.IsTrue(steps.isPlaying);
            Assert.That(steps.volume, Is.InRange(.44f, .491f));
            var flash=motor.GetComponent<PlayerFlashlight>();
            flash.RestoreBattery(100);flash.Toggle();
            var click=GameObject.Find("Flashlight switch").GetComponent<AudioSource>();
            Assert.IsTrue(click.isPlaying);Assert.GreaterOrEqual(click.volume,.7f);
        }
        [UnityTest] public IEnumerator InputReleaseCaptureAndDeviceDisconnect()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;Stabilize();
            var reader=Object.FindAnyObjectByType<PlayerInputReader>();
            var instance=(InputActionAsset)typeof(PlayerInputReader).GetField("instance",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(reader);
            var keyboard=InputSystem.AddDevice<Keyboard>("RevisionKeyboard");var previous=InputSystem.settings.editorInputBehaviorInPlayMode;
            try
            {
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                instance.devices=new InputDevice[]{keyboard};var move=instance.FindAction("Player/Move");var sprint=instance.FindAction("Player/Sprint");
                for(int i=0;i<12;i++)
                {
                    reader.SetModalOpen(false);InputSystem.QueueStateEvent(keyboard,new KeyboardState(i%2==0?Key.W:Key.D,Key.LeftShift));InputSystem.Update();
                    Assert.That(move.ReadValue<Vector2>().sqrMagnitude,Is.GreaterThan(.9f));Assert.That(sprint.IsPressed(),Is.True);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();Assert.That(move.ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));Assert.That(sprint.IsPressed(),Is.False);
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));InputSystem.Update();
                reader.SendMessage("OnApplicationFocus",false);Assert.That(move.enabled,Is.False);Assert.That(move.ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));Assert.That(sprint.IsPressed(),Is.False);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();reader.SetModalOpen(false);InputSystem.Update();Assert.That(move.ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));
                InputSystem.RemoveDevice(keyboard);Assert.That(reader.HasControl,Is.False);
            }
            finally{if(keyboard.added)InputSystem.RemoveDevice(keyboard);InputSystem.settings.editorInputBehaviorInPlayMode=previous;}
        }
        [UnityTest] public IEnumerator DeerRunsAndRequiresAimedUnobstructedFlashlight()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;Stabilize();
            var motor=Object.FindAnyObjectByType<FirstPersonMotor>();var comp=motor.GetComponent<PlayerComposure>();var flash=motor.GetComponent<PlayerFlashlight>();var camera=motor.GetComponentInChildren<Camera>();
            var director=Object.FindAnyObjectByType<HallucinationDirector>();comp.Apply(25-comp.Current,"Test low");flash.SwitchOff();
            bool started=false;
            foreach(var node in Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None).SelectMany(r=>r.GetComponentsInChildren<Transform>().Skip(1)))
            {motor.Teleport(node.position+Vector3.up*.2f);camera.transform.rotation=Quaternion.LookRotation(Vector3.forward);Physics.SyncTransforms();if(director.Request(3)){started=true;break;}}
            Assert.That(started,Is.True,director.PlacementStatus);
            var beast=Object.FindObjectsByType<SanityBeastHallucination>(FindObjectsSortMode.None).Single(b=>b.enabled);var start=beast.transform.position;beast.Tick(.15f);Assert.That(Vector3.Distance(start,beast.transform.position),Is.GreaterThan(.1f));
            flash.Toggle();camera.transform.LookAt(camera.transform.position+camera.transform.position-beast.transform.position);Assert.That(beast.Illuminated,Is.False);
            camera.transform.LookAt(beast.transform.position+Vector3.up*1.1f);
            var beam=Ref<Light>(beast,"beam");float range=beam.range;beam.range=1;Assert.That(beast.Illuminated,Is.False);beam.range=range;
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.transform.position=Vector3.Lerp(camera.transform.position,beast.transform.position+Vector3.up*1.1f,.5f);blocker.transform.localScale=Vector3.one*2;Physics.SyncTransforms();Assert.That(beast.Illuminated,Is.False);Object.DestroyImmediate(blocker);Physics.SyncTransforms();
            Assert.That(beast.Illuminated,Is.True);beast.Tick(.3f);Assert.That(beast.Status,Is.EqualTo("Dismissed"));
            Assert.That(director.Request(3),Is.False,"Event cooldown prevents immediate repeat");beast.Tick(70);flash.SwitchOff();Assert.That(director.Request(3),Is.True,director.PlacementStatus);
            var noise=Ref<NoiseChannel>(motor.GetComponent<NoiseExposure>(),"channel");int emissions=0;void Heard(NoiseEvent e){emissions++;}noise.Emitted+=Heard;
            try{float before=comp.Current;beast.Tick(3.1f);Assert.That(beast.Status,Is.EqualTo("FailedReaction"));Assert.That(comp.Current,Is.EqualTo(before-12).Within(.01));Assert.That(emissions,Is.Zero);Assert.That(Ref<AudioSource>(beast,"scream").isPlaying,Is.True);}finally{noise.Emitted-=Heard;}
        }
        [UnityTest] public IEnumerator ToolboxRewardsFailureAndNoFarming()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;Stabilize();
            var player=Object.FindAnyObjectByType<FirstPersonMotor>();var actor=player.GetComponent<PlayerInteractor>();var inventory=player.GetComponent<PlayerInventory>();var comp=player.GetComponent<PlayerComposure>();
            var boxes=Object.FindObjectsByType<ToolboxInteractable>(FindObjectsSortMode.None);Assert.That(boxes.Length,Is.EqualTo(4));
            var terrain=Object.FindAnyObjectByType<Terrain>();var approach=boxes[0].transform.position-Vector3.forward*1.6f;approach.y=terrain.SampleHeight(approach)+terrain.transform.position.y+.1f;
            player.Teleport(approach);player.GetComponentInChildren<Camera>().transform.LookAt(boxes[0].transform.position);Physics.SyncTransforms();actor.RefreshTarget();Assert.That(actor.Target,Is.EqualTo(boxes[0]),"Real interaction ray must select the active QTE rather than the disabled legacy pickup");
            int batteries=0,flares=0,clues=0;for(int i=0;i<10000;i++){switch(boxes[0].RollReward((i+.5f)/10000)){case ToolboxReward.Battery:batteries++;break;case ToolboxReward.Flare:flares++;break;default:clues++;break;}}
            Assert.That(batteries,Is.EqualTo(8900));Assert.That(flares,Is.EqualTo(800));Assert.That(clues,Is.EqualTo(300));
            var hunt=Object.FindAnyObjectByType<HuntController>();hunt.Tick(61,true);var exposure=player.GetComponent<NoiseExposure>();
            boxes[0].Interact(actor);boxes[0].TickSearch(true,.01f);Assert.That(boxes[0].Searching,Is.False);Assert.That(boxes[0].CanInteract,Is.False);Assert.That(exposure.Current,Is.EqualTo(20).Within(.01));Assert.That(Ref<AudioSource>(boxes[0],"feedback").isPlaying,Is.True);
            // Force each reward branch to verify integration separately from distribution.
            for(int branch=0;branch<3;branch++)
            {
                var box=boxes[branch+1];Set(box,"batteryWeight",branch==0?1:0);Set(box,"flareWeight",branch==1?1:0);Set(box,"clueWeight",branch==2?1:0);
                int quantity=inventory.Slots.Sum(s=>s.Quantity);comp.Apply(50-comp.Current,"Clue test");box.Interact(actor);box.TickSearch(true,(box.WindowStart+box.WindowWidth*.5f)*box.SearchSeconds);
                Assert.That(box.Searching,Is.False);
                if(branch==2){Assert.That(inventory.Slots.Sum(s=>s.Quantity),Is.EqualTo(quantity));Assert.That(box.GetComponentInChildren<ClueDiscovery>().IsDiscovered,Is.True);Assert.That(comp.Current,Is.EqualTo(60).Within(.01));}
                else Assert.That(inventory.Slots.Sum(s=>s.Quantity),Is.EqualTo(quantity+1));
                Assert.That(box.CanInteract,Is.False);box.Interact(actor);Assert.That(box.Searching,Is.False);
            }
        }
        [UnityTest] public IEnumerator LightTradeoffsBreathAndHud()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;Stabilize();
            var player=Object.FindAnyObjectByType<FirstPersonMotor>();var lights=player.GetComponent<HandheldLights>();Assert.That(lights,Is.Not.Null);
            var flash=player.GetComponent<PlayerFlashlight>();var exposure=player.GetComponent<NoiseExposure>();var hunt=Object.FindAnyObjectByType<HuntController>();hunt.Tick(61,true);
            // The current recorded-audio build explicitly excludes both prototype lights.
            bool wasLit = flash.IsActive;
            Assert.False(lights.Use(HandheldLightKind.Lighter));
            Assert.False(lights.Use(HandheldLightKind.Lantern));
            lights.Tick(3,true);
            Assert.AreEqual(wasLit,flash.IsActive);
            Assert.False(Ref<Light>(lights,"lighter").enabled);
            Assert.False(Ref<Light>(lights,"lantern").enabled);
            Assert.Zero(exposure.Current);
            lights.Use(HandheldLightKind.Flashlight);Assert.That(Ref<Light>(lights,"lantern").enabled,Is.False);Assert.That(flash.IsActive,Is.True);
            var inventory=player.GetComponent<PlayerInventory>();var flare=AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/HerFootsteps/PlaytestRevision/Flare.asset");Assert.That(inventory.TryAdd(flare),Is.True);
            int flareSlot=inventory.Slots.ToList().FindIndex(s=>s.Item==flare);Assert.That(inventory.TryUse(flareSlot),Is.True);Assert.That(flash.IsActive,Is.False);Assert.That(Ref<Light>(lights,"flare").enabled,Is.True);lights.Tick(26,false);Assert.That(Ref<Light>(lights,"flare").enabled,Is.False);
            var hiding=player.GetComponent<PlayerHiding>();var breath=player.GetComponent<PlayerBreath>();breath.enabled=false;
            var spot=Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).First(h=>h.CanInteract);Assert.That(hiding.TryEnter(spot),Is.True);breath.enabled=true;
            breath.Tick(true,2.25f);Assert.That(breath.ReleaseCue,Is.True);breath.Tick(false,.1f);Assert.That(breath.IsForcedRecovery,Is.False);
            float before=exposure.Current;breath.Tick(true,3.2f);Assert.That(breath.IsForcedRecovery,Is.True);Assert.That(exposure.Current,Is.EqualTo(before+18).Within(.01));Assert.That(breath.ReleaseRequired,Is.True);hiding.ForceLeave();
            foreach(var shelter in Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None))
            {Assert.That(hiding.TryEnter(shelter),Is.True,shelter.name+" capsule must be clear");Assert.That(hiding.TryLeave(),Is.True,shelter.name+" exit must be clear");}
            Assert.That(Object.FindAnyObjectByType<FlashlightIndicator>().rectTransform.anchorMin,Is.EqualTo(new Vector2(0,1)));
            Assert.That(GameObject.Find("Flashlight percent"),Is.Null,"Text indicator should be inactive");
            Assert.That(GameObject.Find("Playtest revision - green ground cover (editable)").GetComponentsInChildren<Collider>().Length,Is.Zero);
        }
        [TearDown]public void Restore(){Time.timeScale=1;AudioListener.pause=false;}
    }
}
#endif
