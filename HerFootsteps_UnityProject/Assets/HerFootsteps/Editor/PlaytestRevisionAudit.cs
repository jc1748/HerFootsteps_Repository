using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace HerFootsteps.Editor
{
    public static class PlaytestRevisionAudit
    {
        [MenuItem("Her Footsteps/Presentation/Audit Playtest Revision")]
        public static void Audit()
        {
            var report = new StringBuilder();
            var scene = EditorSceneManager.GetActiveScene();
            report.AppendLine($"Scene {scene.path}; dirty={scene.isDirty}");
            foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => c != null && (c is FirstPersonMotor || c is PlayerInputReader || c is NoiseExposure || c is HuntController || c is HallucinationEvent)))
                report.AppendLine(c.name + " " + EditorJsonUtility.ToJson(c));
            foreach (var terrain in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
                report.AppendLine($"TERRAIN {AssetDatabase.GetAssetPath(terrain.terrainData)} position={terrain.transform.position} size={terrain.terrainData.size}");
            var nav=NavMesh.CalculateTriangulation();var bounds=new Bounds();float area=0;
            if(nav.vertices.Length>0){bounds=new Bounds(nav.vertices[0],Vector3.zero);foreach(var p in nav.vertices)bounds.Encapsulate(p);}
            for(int i=0;i<nav.indices.Length;i+=3){var a=nav.vertices[nav.indices[i+1]]-nav.vertices[nav.indices[i]];var b=nav.vertices[nav.indices[i+2]]-nav.vertices[nav.indices[i]];area+=Vector3.Cross(a,b).magnitude*.5f;}
            report.AppendLine($"NAVMESH bounds={bounds}, triangle surface area={area:F1}m2 (includes slopes/decks, not a pacing measurement)");
            foreach (var r in Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None))
            {
                var points = r.GetComponentsInChildren<Transform>().Skip(1).ToArray();
                float length = 0; for (int i=1;i<points.Length;i++) length += Vector3.Distance(points[i-1].position,points[i].position);
                report.AppendLine($"ROUTE {r.name} nodes={points.Length} straight segment length={length:F1}m");
            }
            foreach (string path in AssetDatabase.FindAssets("t:GameObject",new[]{"Assets/Vegetation","Assets/Forst"}).Select(AssetDatabase.GUIDToAssetPath))
                report.AppendLine("ASSET " + path);
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/PlaytestRevision-audit.txt",report.ToString());
        }
        [MenuItem("Her Footsteps/Presentation/Validate Survival Scene")]
        public static void Validate()
        {
            var report=new StringBuilder();var motor=Object.FindAnyObjectByType<FirstPersonMotor>();var cc=motor.GetComponent<CharacterController>();Physics.SyncTransforms();
            float radius=Mathf.Max(.01f,cc.radius-cc.skinWidth),half=Mathf.Max(0,cc.height*.5f-cc.radius);int failures=0;
            foreach(var spot in Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None))
            foreach(var marker in new[]{spot.HidingPosition,spot.ExitPosition}.Where(p=>p!=null))
            {
                var c=marker.position+cc.center;var hits=Physics.OverlapCapsule(c+Vector3.up*half,c-Vector3.up*half,radius,Physics.AllLayers,QueryTriggerInteraction.Ignore).Where(hit=>hit!=cc && !hit.transform.IsChildOf(motor.transform)).ToArray();
                if(hits.Length>0)failures++;report.AppendLine($"HIDING {spot.name}/{marker.name} at {marker.position}: "+(hits.Length==0?"CLEAR":string.Join(", ",hits.Select(h=>h.name+" at "+h.transform.position))));
            }
            NavMesh.SamplePosition(motor.transform.position,out var start,3,NavMesh.AllAreas);int destinations=0;
            foreach(var point in Object.FindObjectsByType<BlockoutRoute>(FindObjectsSortMode.None).SelectMany(r=>r.GetComponentsInChildren<Transform>().Skip(1)))
            {
                var path=new NavMeshPath();bool pass=NavMesh.SamplePosition(point.position,out var destination,3,NavMesh.AllAreas)&&NavMesh.CalculatePath(start.position,destination.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                if(!pass)failures++;destinations++;report.AppendLine($"ROUTE {point.parent.name}/{point.name}: {pass}");
            }
            report.AppendLine($"Destination checks={destinations}, failures={failures}");File.WriteAllText("Logs/PlaytestRevision-navigation.txt",report.ToString());
        }
        [MenuItem("Her Footsteps/Presentation/Repair Shelter Ground Clearance")]
        public static void RepairShelters()
        {
            if(EditorApplication.isPlaying)throw new System.Exception("Edit Mode only");
            var motor=Object.FindAnyObjectByType<FirstPersonMotor>();var cc=motor.GetComponent<CharacterController>();var terrain=Object.FindAnyObjectByType<Terrain>();var report=new StringBuilder();
            float radius=Mathf.Max(.01f,cc.radius-cc.skinWidth),half=Mathf.Max(0,cc.height*.5f-cc.radius);
            foreach(var spot in Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None))foreach(var marker in new[]{spot.HidingPosition,spot.ExitPosition}.Where(p=>p!=null))
            {
                var center=marker.position+cc.center;
                var hits=Physics.OverlapCapsule(center+Vector3.up*half,center-Vector3.up*half,radius,Physics.AllLayers,QueryTriggerInteraction.Ignore).Where(h=>h!=cc && !h.transform.IsChildOf(motor.transform)).ToArray();
                if(hits.Length==0)continue;
                var before=marker.position;var after=before;float ground=terrain.SampleHeight(before)+terrain.transform.position.y;bool found=false;
                // Fit the original capsule between terrain and the existing shelter roof.
                // A fixed upward offset can solve the floor while creating a ceiling collision.
                for(float y=ground-.2f;y<=ground+.4f;y+=.005f)
                {
                    after.y=y;var c=after+cc.center;
                    bool blocked=Physics.OverlapCapsule(c+Vector3.up*half,c-Vector3.up*half,radius,Physics.AllLayers,QueryTriggerInteraction.Ignore).Any(h=>h!=cc && !h.transform.IsChildOf(motor.transform));
                    if(!blocked){found=true;break;}
                }
                if(!found && marker==spot.HidingPosition && spot.ExitPosition!=null)
                {
                    var toward=spot.ExitPosition.position-before;toward.y=0;toward.Normalize();
                    for(float offset=.15f;offset<=.61f && !found;offset+=.15f)
                    {
                        after=before+toward*offset;float nearbyGround=terrain.SampleHeight(after)+terrain.transform.position.y;
                        for(float y=nearbyGround-.2f;y<=nearbyGround+.4f;y+=.005f)
                        {
                            after.y=y;var c=after+cc.center;
                            if(!Physics.OverlapCapsule(c+Vector3.up*half,c-Vector3.up*half,radius,Physics.AllLayers,QueryTriggerInteraction.Ignore).Any(h=>h!=cc && !h.transform.IsChildOf(motor.transform))){found=true;break;}
                        }
                    }
                }
                if(!found && hits.All(h=>h.name=="Root roof"))
                {
                    var roof=hits[0].transform;var originalRoof=roof.position;after=before;
                    for(int step=1;step<=8;step++)
                    {
                        roof.position=originalRoof+Vector3.up*(step*.05f);Physics.SyncTransforms();var c=after+cc.center;
                        if(Physics.OverlapCapsule(c+Vector3.up*half,c-Vector3.up*half,radius,Physics.AllLayers,QueryTriggerInteraction.Ignore).Any(h=>h!=cc && !h.transform.IsChildOf(motor.transform)))continue;
                        found=true;PrefabUtility.RecordPrefabInstancePropertyModifications(roof);report.AppendLine($"{spot.name}: raised only existing roof by {step*.05f:F2}m for head clearance; shelter root and X/Z preserved");break;
                    }
                    if(!found){roof.position=originalRoof;Physics.SyncTransforms();}
                }
                if(!found){report.AppendLine($"NO CLEAR CAPSULE: {spot.name}/{marker.name}; no further changes");continue;}
                marker.position=after;PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
                report.AppendLine($"{spot.name}/{marker.name}: {before.ToString("F4")} -> {after.ToString("F4")} (measured capsule clearance; horizontal shift={Vector2.Distance(new Vector2(before.x,before.z),new Vector2(after.x,after.z)):F3}m; shelter geometry unchanged)");
            }
            Physics.SyncTransforms();var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.AppendAllText("Logs/PlaytestRevision-shelter-clearance.txt",report.ToString());Validate();
        }
    }
}
