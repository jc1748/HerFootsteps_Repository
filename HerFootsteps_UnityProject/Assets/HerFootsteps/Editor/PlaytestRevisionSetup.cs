using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace HerFootsteps.Editor
{
    public static class PlaytestRevisionSetup
    {
        public const string Folder="Assets/HerFootsteps/PlaytestRevision";
        static void Set(Object o,string field,object value)=>Milestone6Setup.Set(o,field,value);
        static void Integer(Object o,string field,int value){var s=new SerializedObject(o);s.FindProperty(field).intValue=value;s.ApplyModifiedPropertiesWithoutUndo();if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
        static void List(Object o,string field,Object[] values){var s=new SerializedObject(o);var p=s.FindProperty(field);p.arraySize=values.Length;for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];s.ApplyModifiedPropertiesWithoutUndo();if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
        static T Find<T>() where T:Component=>Object.FindAnyObjectByType<T>();
        static T Reference<T>(Object o,string field) where T:Object=>new SerializedObject(o).FindProperty(field).objectReferenceValue as T;
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));}
        [MenuItem("Her Footsteps/Presentation/Apply Playtest Revision")]
        public static void Apply()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.path!=Milestone7BSetup.ScenePath)throw new Exception("Open the current M7B forest in Edit Mode.");
            if(Find<HandheldLights>()!=null)throw new Exception("Revision already applied; refusing duplicate dressing and rewards.");
            EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Logs/PlaytestRevision-backup");
            if(!File.Exists("Logs/PlaytestRevision-backup/Forest-before-features.unity"))File.Copy(scene.path,"Logs/PlaytestRevision-backup/Forest-before-features.unity");
            var terrain=Find<Terrain>();string terrainPath=AssetDatabase.GetAssetPath(terrain.terrainData);string terrainHash=Hash(terrainPath);
            if(!File.Exists("Logs/PlaytestRevision-backup/Terrain.asset"))File.Copy(terrainPath,"Logs/PlaytestRevision-backup/Terrain.asset");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var player=Find<FirstPersonMotor>();var input=player.GetComponent<PlayerInputReader>();var comp=player.GetComponent<PlayerComposure>();
            var flashlight=player.GetComponent<PlayerFlashlight>();var camera=player.GetComponentInChildren<Camera>();
            var noise=AssetDatabase.LoadAssetAtPath<NoiseChannel>("Assets/HerFootsteps/Settings/PrototypeNoise.asset");
            var report=new StringBuilder();
            var director=Find<HallucinationDirector>();var oldWildlife=Find<WildlifeHallucination>();
            var visual=Reference<GameObject>(oldWildlife,"visualRoot");oldWildlife.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(oldWildlife);
            var oldBeast=Find<SanityBeastHallucination>();oldBeast.enabled=false;
            var deer=oldWildlife.gameObject.AddComponent<SanityBeastHallucination>();
            Set(deer,"visualRoot",visual);Set(deer,"composure",comp);Set(deer,"director",director);Set(deer,"automatic",false);
            Set(deer,"duration",3.2f);Set(deer,"cooldown",65f);Set(deer,"activationRange",20f);Set(deer,"reactionWindow",2.5f);Set(deer,"failureComposurePenalty",12f);
            Set(deer,"flashlight",flashlight);Set(deer,"beam",Reference<Light>(oldBeast,"beam"));Set(deer,"scream",Reference<AudioSource>(oldBeast,"scream"));
            foreach(var whisper in Object.FindObjectsByType<WhisperHallucination>(FindObjectsSortMode.None))
            {var voice=Reference<AudioSource>(whisper,"voice");if(voice!=null){voice.Stop();voice.clip=null;}whisper.enabled=false;}
            List(director,"events",new Object[]{null,Find<PhantomFootstepsHallucination>(),null,deer});
            Set(director,"recoveryInterval",22f);
            Set(player.GetComponent<PresentationDebugMode>(),"eventHint","F9 phantom footsteps | F11 deer sanity beast");
            var lights=player.gameObject.AddComponent<HandheldLights>();Set(lights,"input",input);Set(lights,"flashlight",flashlight);Set(lights,"noise",noise);Set(flashlight,"handheld",lights);
            var lighter=LightModel(camera.transform,"Lighter",new Color(1,.48f,.14f),new Vector3(.25f,-.3f,.5f),PrimitiveType.Cube,new Vector3(.05f,.1f,.03f));
            var lantern=LightModel(camera.transform,"Lantern",new Color(1,.72f,.35f),new Vector3(.3f,-.3f,.55f),PrimitiveType.Cylinder,new Vector3(.13f,.16f,.13f));
            var flare=LightModel(camera.transform,"Flare",new Color(1,.15f,.06f),new Vector3(.25f,-.28f,.5f),PrimitiveType.Cylinder,new Vector3(.025f,.12f,.025f));
            Set(lights,"lighter",lighter);Set(lights,"lighterModel",lighter.gameObject);Set(lights,"lantern",lantern);Set(lights,"lanternModel",lantern.gameObject);Set(lights,"flare",flare);Set(lights,"flareModel",flare.gameObject);
            var clang=MechanicalCue();
            var rattle=player.gameObject.AddComponent<AudioSource>();rattle.playOnAwake=false;rattle.clip=clang;rattle.volume=.12f;rattle.spatialBlend=1;rattle.maxDistance=12;Set(lights,"rattle",rattle);
            var flashItem=Item("Flashlight",HandheldLightKind.Flashlight,false);var lighterItem=Item("Lighter",HandheldLightKind.Lighter,false);var lanternItem=Item("Lantern",HandheldLightKind.Lantern,false);var flareItem=Item("Flare",HandheldLightKind.Flare,true);
            // Existing player inventory starts empty; reserve equipment slots without replacing supplies.
            var inventory=player.GetComponent<PlayerInventory>();var inv=new SerializedObject(inventory);var slots=inv.FindProperty("slots");slots.arraySize=Mathf.Max(slots.arraySize,inventory.Capacity);
            foreach(var item in new[]{flashItem,lighterItem,lanternItem})
            {
                bool added=false;
                for(int i=0;i<inventory.Capacity;i++)if(slots.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue==null)
                {slots.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue=item;slots.GetArrayElementAtIndex(i).FindPropertyRelative("quantity").intValue=1;added=true;break;}
                if(!added)throw new Exception("No empty equipment slot; existing supplies were preserved.");
            }
            inv.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(inventory);
            var boxes=new List<ToolboxInteractable>();
            foreach(var pickup in Object.FindObjectsByType<InventoryPickup>(FindObjectsSortMode.None).Where(p=>p.name.StartsWith("Toolbox")).ToArray())
            {
                var battery=Reference<ItemDefinition>(pickup,"item");pickup.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
                var box=pickup.gameObject.AddComponent<ToolboxInteractable>();Set(box,"battery",battery);Set(box,"flare",flareItem);Set(box,"noise",noise);
                var sound=pickup.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=1;sound.volume=.65f;sound.maxDistance=22;Set(box,"feedback",sound);Set(box,"failureClip",clang);
                var clue=new GameObject("Optional toolbox discovery").AddComponent<ClueDiscovery>();clue.transform.SetParent(box.transform,false);
                Set(clue,"clueId","optional-toolbox-drawing-"+boxes.Count);Set(clue,"title","A small drawing — one of hers.");Set(clue,"recovery",10f);
                List(box,"optionalClues",new Object[]{clue});boxes.Add(box);
            }
            Set(player.GetComponent<PlayerBreath>(),"controlledRelease",true);
            var panic=player.gameObject.AddComponent<AudioSource>();panic.playOnAwake=false;panic.spatialBlend=1;panic.volume=.2f;panic.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HerFootsteps/Milestone7C/SanityScream.wav");Set(player.GetComponent<PlayerBreath>(),"panicAudio",panic);
            Hud(player,boxes.ToArray());
            int grounded=GroundTrees(terrain,out float maxGroundShift);int foliage=Dress(terrain,report);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            if(Hash(terrainPath)!=terrainHash)throw new Exception("Terrain unexpectedly changed. Review backup before continuing.");
            report.AppendLine($"Toolboxes={boxes.Count}; snapped tree roots={grounded}, max vertical correction={maxGroundShift:F3}m; new foliage={foliage}");
            report.AppendLine($"Terrain SHA256 unchanged: {terrainHash}. No terrain, route, landmark, or NavMesh regeneration.");
            File.WriteAllText("Logs/PlaytestRevision-setup.txt",report.ToString());
        }
        static Light LightModel(Transform parent,string name,Color color,Vector3 position,PrimitiveType type,Vector3 scale)
        {
            var go=new GameObject(name+" - temporary handheld model");go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var part=GameObject.CreatePrimitive(type);part.transform.SetParent(go.transform,false);part.transform.localScale=scale;Object.DestroyImmediate(part.GetComponent<Collider>());
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.color=Color.Lerp(color,Color.gray,.6f);AssetDatabase.CreateAsset(material,Folder+"/"+name+".mat");part.GetComponent<Renderer>().sharedMaterial=material;part.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.shadows=LightShadows.Soft;light.enabled=false;go.SetActive(false);return light;
        }
        static ItemDefinition Item(string name,HandheldLightKind kind,bool consumable)
        {
            var effect=ScriptableObject.CreateInstance<HandheldLightItemEffect>();Integer(effect,"kind",(int)kind);AssetDatabase.CreateAsset(effect,Folder+"/"+name+"Effect.asset");
            var item=ScriptableObject.CreateInstance<ItemDefinition>();Set(item,"displayName",name);Set(item,"description",name+". R equips and lights; F toggles. "+(kind==HandheldLightKind.Lantern?"Carrying or using it makes noise.":kind==HandheldLightKind.Lighter?"Quiet, very short range.":kind==HandheldLightKind.Flare?"Burns for 25 seconds.":"Aim at sanity beasts."));
            Set(item,"useEffect",effect);Set(item,"consumable",consumable);Set(item,"removable",consumable);Integer(item,"maximumStack",consumable?3:1);AssetDatabase.CreateAsset(item,Folder+"/"+name+".asset");return item;
        }
        static void Anchor(RectTransform r,Vector2 anchor,Vector2 position,Vector2 size)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;}
        static Text Label(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size,int font=22)
        {var text=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);Anchor(text.rectTransform,anchor,position,size);text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=font;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(.8f,.85f,.79f);text.raycastTarget=false;return text;}
        static Image Graphic(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {var image=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);Anchor(image.rectTransform,new Vector2(.5f,.5f),position,size);image.color=color;image.raycastTarget=false;return image;}
        static void Hud(FirstPersonMotor player,ToolboxInteractable[] boxes)
        {
            var canvas=player.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            Set(player.GetComponent<PresentationHud>(),"showLegacyFlashlightText",false);
            var readout=canvas.GetComponent<HorrorHudReadout>();var batteryText=Reference<Text>(readout,"batteryText");if(batteryText!=null)batteryText.gameObject.SetActive(false);Set(readout,"batteryText",null);
            var battery=canvas.GetComponentInChildren<FlashlightIndicator>();Anchor(battery.rectTransform,new Vector2(0,1),new Vector2(110,-70),new Vector2(115,65));
            var imported=Graphic(canvas.transform,"Existing imported battery symbol",Vector2.zero,new Vector2(36,48),Color.white);imported.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HerFootsteps/Presentation/BatteryIcon.png");imported.preserveAspect=true;Anchor(imported.rectTransform,new Vector2(0,1),new Vector2(35,-70),new Vector2(30,40));
            var exposure=canvas.GetComponentInChildren<NoiseExposureIndicator>();var label=exposure.GetComponentInChildren<Text>();Set(exposure,"stateLabel",label);label.fontSize=18;label.rectTransform.sizeDelta=new Vector2(580,35);
            var hud=canvas.gameObject.AddComponent<SurvivalInteractionHud>();Set(hud,"breath",player.GetComponent<PlayerBreath>());Set(hud,"hiding",player.GetComponent<PlayerHiding>());List(hud,"toolboxes",boxes);
            Set(hud,"label",Label(canvas.transform,"Breath and toolbox prompt",new Vector2(.5f,.5f),new Vector2(0,-160),new Vector2(800,55)));
            var track=Graphic(canvas.transform,"Interaction timing",new Vector2(0,-205),new Vector2(330,18),new Color(.08f,.11f,.1f,.9f));
            var target=Graphic(track.transform,"Timing window",Vector2.zero,Vector2.zero,Color.green);var marker=Graphic(track.transform,"Timing marker",Vector2.zero,Vector2.zero,Color.white);
            Set(hud,"track",track);Set(hud,"target",target);Set(hud,"marker",marker);
        }
        [MenuItem("Her Footsteps/Presentation/Polish Survival HUD")]
        public static void PolishHud()
        {
            if(EditorApplication.isPlaying)throw new Exception("Edit Mode only");
            const string path="Assets/HerFootsteps/Presentation/BatteryIcon.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();
            var symbol=GameObject.Find("Existing imported battery symbol").GetComponent<Image>();symbol.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(symbol.sprite==null)throw new Exception("Battery sprite import failed");
            foreach(string name in new[]{"Interaction timing","Timing window","Timing marker"})GameObject.Find(name).GetComponent<Image>().enabled=false;
            GameObject.Find("Breath and toolbox prompt").GetComponent<Text>().enabled=false;
            foreach(var light in Object.FindAnyObjectByType<HandheldLights>().GetComponentsInChildren<Light>(true))
                foreach(var renderer in light.GetComponentsInChildren<Renderer>(true))renderer.shadowCastingMode=ShadowCastingMode.Off;
            var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        public static void TuneLightPresentation()
        {
            if(EditorApplication.isPlaying)throw new Exception("Edit Mode only");
            var lights=Find<HandheldLights>();Set(lights,"lighterIntensity",5f);Set(lights,"lanternIntensity",12f);Set(lights,"flareIntensity",18f);
            var lantern=Reference<GameObject>(lights,"lanternModel");var model=lantern.GetComponentInChildren<Renderer>(true);model.transform.localScale=new Vector3(.085f,.105f,.085f);
            const string greenPath=Folder+"/GreenGroundCover.mat";
            var green=AssetDatabase.LoadAssetAtPath<Material>(greenPath);
            if(green==null)
            {
                green=new Material(AssetDatabase.LoadAssetAtPath<Material>(Milestone7CSetup.Folder+"/M7C Grass_P_01.mat"));green.name="Green ground cover";green.enableInstancing=true;
                green.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Vegetation/Textures/Grass_P_01.png"));AssetDatabase.CreateAsset(green,greenPath);
            }
            foreach(string name in new[]{"M7C Ground foliage - editable grass and shrubs","Playtest revision - green ground cover (editable)"})
            {
                var group=GameObject.Find(name);if(group==null)continue;
                foreach(Transform plant in group.transform)
                {
                    if(plant.name.StartsWith("Shrub"))continue;
                    foreach(var renderer in plant.GetComponentsInChildren<Renderer>(true))
                    {renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>green).ToArray();if(PrefabUtility.IsPartOfPrefabInstance(renderer))PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);}
                }
            }
            var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static AudioClip MechanicalCue()
        {
            const int rate=22050;const int frames=11025;string path=Folder+"/ToolboxLatchClang.wav";
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+frames*2);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(frames*2);
                var random=new System.Random(907);
                for(int i=0;i<frames;i++){float t=i/(float)rate;double sample=(Math.Sin(2*Math.PI*780*t)+.45*Math.Sin(2*Math.PI*1231*t)+.25*Math.Sin(2*Math.PI*2093*t))*Math.Exp(-13*t)*.3+(random.NextDouble()*2-1)*Math.Exp(-70*t)*.25;writer.Write((short)(Mathf.Clamp((float)sample,-1,1)*short.MaxValue));}
            }
            AssetDatabase.ImportAsset(path);return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Transform[] Trees()=>Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)).Contains("PF Conifer")).ToArray();
        static int GroundTrees(Terrain terrain,out float largest)
        {
            int count=0;largest=0;
            foreach(var tree in Trees())
            {
                var trunk=tree.GetComponentsInChildren<CapsuleCollider>().FirstOrDefault();
                float bottom=trunk!=null?trunk.bounds.min.y:tree.position.y;
                float shift=terrain.SampleHeight(tree.position)+terrain.transform.position.y-.04f-bottom;
                if(Mathf.Abs(shift)<.015f)continue;
                tree.position+=Vector3.up*shift;PrefabUtility.RecordPrefabInstancePropertyModifications(tree);count++;largest=Mathf.Max(largest,Mathf.Abs(shift));
            }
            return count;
        }
        static int Dress(Terrain terrain,StringBuilder report)
        {
            var old=GameObject.Find("M7C Ground foliage - editable grass and shrubs");int removed=0;
            if(old!=null)foreach(Transform child in old.transform)if(child.name.StartsWith("Shrub")){child.gameObject.SetActive(false);removed++;}
            var prefabs=new[]{"Grass_P.001","Grass_P.002","Grass_P.003"}.Select(n=>AssetDatabase.LoadAssetAtPath<GameObject>(Milestone7CSetup.Folder+"/"+n+".prefab")).ToArray();
            var group=new GameObject("Playtest revision - green ground cover (editable)").transform;
            var trees=Trees();var routes=Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None).Select(r=>r.GetComponentsInChildren<Transform>().Skip(1).Select(t=>t.position).ToArray()).ToArray();
            var protectedPoints=Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Select(t=>t.transform.position).Concat(Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None).SelectMany(h=>new[]{h.HidingPosition.position,h.ExitPosition!=null?h.ExitPosition.position:h.transform.position})).ToArray();
            var data=terrain.terrainData;var origin=terrain.transform.position;var paint=data.GetAlphamaps(0,0,data.alphamapWidth,data.alphamapHeight);var random=new System.Random(907);int count=0;
            Physics.SyncTransforms();
            for(int attempt=0;attempt<10000 && count<1100;attempt++)
            {
                Vector3 p;
                if(trees.Length>0 && attempt%4!=0){var tree=trees[random.Next(trees.Length)];float angle=(float)random.NextDouble()*Mathf.PI*2;float radius=1.2f+(float)random.NextDouble()*4;p=tree.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);}
                else p=origin+new Vector3((float)random.NextDouble()*data.size.x,0,(float)random.NextDouble()*data.size.z);
                float u=(p.x-origin.x)/data.size.x,v=(p.z-origin.z)/data.size.z;if(u<.02f||u>.98f||v<.02f||v>.98f||data.GetSteepness(u,v)>28)continue;
                p.y=terrain.SampleHeight(p)+origin.y;
                if(protectedPoints.Any(q=>Vector3.Distance(p,q)<4))continue;
                if(paint[Mathf.RoundToInt(v*(data.alphamapHeight-1)),Mathf.RoundToInt(u*(data.alphamapWidth-1)),1]>.2f)continue;
                bool route=false;foreach(var line in routes)for(int i=1;i<line.Length;i++){var a=line[i-1];var b=line[i];a.y=b.y=p.y;var d=b-a;var closest=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.01f,d.sqrMagnitude));if(Vector3.Distance(p,closest)<2.2f)route=true;}if(route)continue;
                if(Physics.OverlapCapsule(p+Vector3.up*.35f,p+Vector3.up*1.3f,.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!(c is TerrainCollider)))continue;
                var plant=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[count%prefabs.Length],group);plant.name="Green ground cover "+count.ToString("0000");plant.transform.position=p-Vector3.up*.025f;
                plant.transform.rotation=Quaternion.FromToRotation(Vector3.up,data.GetInterpolatedNormal(u,v))*Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                plant.transform.localScale=Vector3.one*Mathf.Lerp(.32f,.65f,(float)random.NextDouble());PrefabUtility.RecordPrefabInstancePropertyModifications(plant.transform);count++;
            }
            report.AppendLine($"Disabled {removed} brown bare-branch shrub patches; preserved their objects and source assets. Used three existing green grass/ground-cover meshes. No distinct fern or green shrub prefab found in Conifers.");
            return count;
        }
    }
}
