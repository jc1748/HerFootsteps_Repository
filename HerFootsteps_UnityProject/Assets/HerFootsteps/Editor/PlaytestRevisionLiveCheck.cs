using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace HerFootsteps.Editor
{
    // Explicit, local Editor verification commands. No scene mutation outside Play Mode.
    [InitializeOnLoad]
    public static class PlaytestRevisionLiveCheck
    {
        static PlaytestRevisionLiveCheck()=>EditorApplication.update+=Poll;
        [MenuItem("Her Footsteps/Presentation/Play Survival Review")]
        public static void Play(){if(SceneManager.GetActiveScene().path!=Milestone7BSetup.ScenePath)throw new Exception("Open current forest");EditorApplication.isPlaying=true;}
        static void Poll()
        {
            const string request="Library/HerFootsteps/SurvivalLive.request";
            if(!EditorApplication.isPlaying || EditorApplication.isCompiling || !File.Exists(request))return;
            string command;
            try{command=File.ReadAllText(request).Trim();File.Delete(request);}
            catch(IOException){return;} // A file-sync writer may hold the request for one frame.
            if(SceneManager.GetActiveScene().path!=Milestone7BSetup.ScenePath)return;
            try
            {
                var motor=Object.FindAnyObjectByType<FirstPersonMotor>();var comp=motor.GetComponent<PlayerComposure>();var camera=motor.GetComponentInChildren<Camera>();var lights=motor.GetComponent<HandheldLights>();var flash=motor.GetComponent<PlayerFlashlight>();
                var director=Object.FindAnyObjectByType<HallucinationDirector>();var beast=Object.FindObjectsByType<SanityBeastHallucination>(FindObjectsSortMode.None).First(b=>b.enabled);
                if(command=="prepare")
                {motor.enabled=false;director.enabled=false;foreach(var rate in Object.FindObjectsByType<ComposureRateSource>(FindObjectsSortMode.None))rate.enabled=false;comp.Apply(100-comp.Current,"Editor review");}
                else if(command=="lighter"){motor.GetComponent<PresentationHud>().Select(1);lights.Use(HandheldLightKind.Lighter);}
                else if(command=="lantern"){motor.GetComponent<PresentationHud>().Select(2);lights.Use(HandheldLightKind.Lantern);}
                else if(command=="flashlight"){motor.GetComponent<PresentationHud>().Select(0);flash.RestoreBattery(100);lights.Use(HandheldLightKind.Flashlight);}
                else if(command=="toolbox")
                {
                    motor.enabled=false;
                    var box=Object.FindObjectsByType<ToolboxInteractable>(FindObjectsSortMode.None).OrderBy(b=>Vector3.Distance(b.transform.position,motor.transform.position)).First(b=>b.CanInteract);
                    var terrain=Object.FindAnyObjectByType<Terrain>();var p=box.transform.position-box.transform.forward*1.8f;p.y=terrain.SampleHeight(p)+terrain.transform.position.y+.1f;motor.Teleport(p);camera.transform.LookAt(box.transform.position);flash.RestoreBattery(100);lights.Use(HandheldLightKind.Flashlight);box.Interact(motor.GetComponent<PlayerInteractor>());box.TickSearch(false,(box.WindowStart+box.WindowWidth*.45f)*2.4f);Time.timeScale=0;
                }
                else if(command=="toolbox-fail")
                {var box=Object.FindObjectsByType<ToolboxInteractable>(FindObjectsSortMode.None).First(b=>b.Searching);box.TickSearch(false,3);Time.timeScale=1;}
                else if(command=="beast")
                {
                    Time.timeScale=1;comp.Apply(25-comp.Current,"Editor low");flash.SwitchOff();
                    foreach(var p in Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None).SelectMany(r=>r.GetComponentsInChildren<Transform>().Skip(1)))
                    {motor.Teleport(p.position+Vector3.up*.2f);camera.transform.rotation=Quaternion.LookRotation(Vector3.forward);Physics.SyncTransforms();if(director.Request(3))break;}
                    Time.timeScale=.1f;
                }
                else if(command=="aim"){camera.transform.LookAt(beast.transform.position+Vector3.up*1.1f);lights.Use(HandheldLightKind.Flashlight);Time.timeScale=1;}
                else if(command=="beast-fail"){flash.SwitchOff();beast.Tick(3.1f);Time.timeScale=1;}
                else if(command=="breath")
                {var hiding=motor.GetComponent<PlayerHiding>();hiding.TryEnter(Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).First(h=>h.CanInteract));motor.GetComponent<PlayerBreath>().Tick(true,2.25f);Time.timeScale=0;}
                else if(command=="normal"){Time.timeScale=1;motor.GetComponent<PlayerHiding>().ForceLeave();motor.enabled=true;comp.Apply(100-comp.Current,"Editor recover");}
                else if(command=="stop"){Time.timeScale=1;EditorApplication.isPlaying=false;}
                else if(command.StartsWith("capture-")){Directory.CreateDirectory("Logs/PlaytestRevision-visuals");ScreenCapture.CaptureScreenshot("Logs/PlaytestRevision-visuals/"+command.Substring(8)+".png");}
                File.AppendAllText("Logs/PlaytestRevision-live.txt",$"{DateTime.Now:HH:mm:ss} {command}: player={motor.transform.position}, selected={lights.Selected}, flashlight={flash.IsActive}, beast={beast.Status}, exposure={motor.GetComponent<NoiseExposure>().Current}, input={motor.GetComponent<PlayerInputReader>().Move}\n");
            }
            catch(Exception e){Debug.LogException(e);File.AppendAllText("Logs/PlaytestRevision-live.txt",e+"\n");}
        }
    }
}
