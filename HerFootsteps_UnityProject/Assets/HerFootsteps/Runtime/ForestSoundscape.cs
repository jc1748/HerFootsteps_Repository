using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace HerFootsteps
{
    public sealed class ForestSoundscape : MonoBehaviour
    {
        [SerializeField] AudioMixer mixer;
        [SerializeField] AudioClip forestA, forestB, eerie, insects, beastCall, click;
        [SerializeField] AudioClip[] owls;
        [SerializeField] Vector2 wildlifeInterval = new Vector2(45,120);
        [SerializeField] Vector2 distantCallInterval = new Vector2(70,140);
        [SerializeField] float fadeSeconds=4;
        [SerializeField] float bedVolume=.12f, insectVolume=.16f, eerieVolume=.08f, wildlifeVolume=.24f, cryptidVolume=.35f;
        AudioSource[] beds;
        AudioSource owl, cryptid, switchSound, walkSound, runSound;
        [SerializeField] AudioClip[] walkClips;
        [SerializeField] AudioClip runClip;
        [SerializeField, Min(.1f)] float stepDistance=1.5f;
        [SerializeField, Range(0,1)] float walkVolume=.78f, runVolume=.82f, switchVolume=.8f;
        [Tooltip("Movement playback multiplier during owl calls, cryptid calls and hunt warnings.")]
        [SerializeField, Range(0,1)] float movementUnderCues = .6f;
        float strideGain = 1, movementGain = 1;
        FirstPersonMotor motor;
        float distance;
        int lastStep=-1;
        HuntController hunt;
        public WatchtowerAccess tower;
        [Range(0,1)] public float lookoutAmbience = .45f;
        PlayerComposure composure;
        PlayerFlashlight flash;
        PlayerInputReader input;
        readonly string[] categories={"Master","Ambience","Sound Effects","Music"};
        readonly float[] levels=new float[4];
        bool settingsOpen;
        AudioSource Source(string label,Transform parent,string group,AudioClip clip,float spatial,float volume,bool loop=false)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            var source=go.AddComponent<AudioSource>();
            source.playOnAwake=false;source.clip=clip;source.spatialBlend=spatial;source.volume=volume;
            source.loop=loop;source.dopplerLevel=0;source.minDistance=5;source.maxDistance=85;
            source.rolloffMode=AudioRolloffMode.Linear;
            Route(source,group);
            if(loop && clip!=null)source.Play();
            return source;
        }
        public void Route(AudioSource source,string group)
        {
            if(mixer==null)return;
            var matches=mixer.FindMatchingGroups(group);
            foreach(var match in matches)if(match.name==group){source.outputAudioMixerGroup=match;return;}
        }
        void Start()
        {
            hunt=FindAnyObjectByType<HuntController>();composure=FindAnyObjectByType<PlayerComposure>();
            flash=composure.GetComponent<PlayerFlashlight>();input=composure.GetComponent<PlayerInputReader>();
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
            {
                if(source.loop && source.playOnAwake){source.Stop();source.enabled=false;continue;}
                Route(source,source.GetComponentInParent<ToolboxInteractable>()!=null || source.GetComponent<NoiseObstacle>()!=null?"Environmental SFX":
                    source.name.Contains("warning")?"Cryptid SFX":source.transform.IsChildOf(composure.transform)?"Player SFX":"Psychological SFX");
            }
            for(int i=0;i<levels.Length;i++)ApplyGain(i,PlayerPrefs.GetFloat("Forest."+categories[i],i==0?.8f:1f));
            beds=new[]{Source("Forest bed A",transform,"Forest Ambience",forestA,0,bedVolume,true),
                Source("Forest bed B",transform,"Forest Ambience",forestB,0,bedVolume,true),
                Source("Eerie bed",transform,"Eerie Atmosphere",eerie,0,eerieVolume,true),
                Source("Insects",transform,"Insects",insects,0,insectVolume,true)};
            owl=Source("Owl calls",transform,"Wildlife",null,1,wildlifeVolume);
            cryptid=Source("Cryptid voice",hunt.Cryptid.transform,"Cryptid SFX",beastCall,1,cryptidVolume);
            switchSound=Source("Flashlight switch",flash.transform,"Player SFX",click,0,switchVolume);
            flash.Switched+=Switch;
            motor=composure.GetComponent<FirstPersonMotor>();
            walkSound=Source("Player steps",motor.transform,"Player SFX",null,0,walkVolume);
            runSound=Source("Player running",motor.transform,"Player SFX",runClip,0,runVolume);
            runSound.loop=true;
            motor.Moved+=Movement;
            StartCoroutine(Wildlife());StartCoroutine(Creature());
        }
        void Movement(FirstPersonMotor.MovementStep step)
        {
            bool moving=step.Grounded && step.HorizontalDistance > step.DeltaTime*.1f && !motor.MovementLocked;
            bool running=moving && step.Sprinting;
            if(running)
            {
                if(walkSound.isPlaying) walkSound.Stop();
                if(!runSound.isPlaying && runSound.clip!=null) runSound.Play();
                distance=0;
                return;
            }
            if(runSound.isPlaying) runSound.Stop();
            if(!moving){distance=0;return;}
            distance+=step.HorizontalDistance;
            if(distance<stepDistance || walkClips==null || walkClips.Length==0)return;
            distance%=stepDistance;
            lastStep=lastStep<0 || walkClips.Length==1 ? Random.Range(0,walkClips.Length) : (lastStep+Random.Range(1,walkClips.Length))%walkClips.Length;
            walkSound.pitch=Random.Range(.96f,1.04f);
            strideGain = Random.Range(.9f,1f);
            walkSound.volume = walkVolume * strideGain * movementGain;
            walkSound.clip=walkClips[lastStep];
            walkSound.Play();
        }
        void Switch(){if(switchSound!=null)switchSound.Play();}
        bool Hunting => hunt.State==HuntState.Warning || hunt.State==HuntState.Active || hunt.State==HuntState.Failed;
        IEnumerator Wildlife()
        {
            int previous=-1;
            while(true)
            {
                yield return new WaitForSeconds(Random.Range(wildlifeInterval.x,wildlifeInterval.y));
                if(Hunting || owls.Length==0)continue;
                int i=previous<0 || owls.Length==1?Random.Range(0,owls.Length):(previous+Random.Range(1,owls.Length))%owls.Length;
                var direction=Quaternion.Euler(0,Random.Range(0,360),0)*Vector3.forward;
                owl.transform.position=composure.transform.position+direction*Random.Range(12f,29f)+Vector3.up*4;
                owl.pitch=Random.Range(.94f,1.04f);owl.clip=owls[i];owl.Play();previous=i;
                yield return new WaitWhile(()=>owl.isPlaying);
            }
        }
        IEnumerator Creature()
        {
            float remaining=Random.Range(distantCallInterval.x,distantCallInterval.y);
            CryptidState previous=CryptidState.Idle;
            while(true)
            {
                yield return new WaitForSeconds(.5f);remaining-=.5f;
                var state=hunt.Cryptid.State;
                bool chaseEntry=hunt.State==HuntState.Active && state==CryptidState.Chase && previous!=state;
                if((remaining<=0 || chaseEntry) && !cryptid.isPlaying && hunt.State!=HuntState.Warning && hunt.State!=HuntState.Failed)
                {
                    cryptid.volume=cryptidVolume*(Hunting?1:.38f);cryptid.pitch=Random.Range(.9f,1.02f);cryptid.Play();
                    remaining=Hunting?Random.Range(8f,18f):Random.Range(distantCallInterval.x,distantCallInterval.y);
                }
                previous=state;
            }
        }
        void Update()
        {
            if(beds==null)return;
            bool cue = owl.isPlaying || cryptid.isPlaying || hunt.State == HuntState.Warning;
            movementGain = Mathf.MoveTowards(movementGain, cue ? movementUnderCues : 1, Time.deltaTime * (cue ? 6 : 1));
            runSound.volume = runVolume * movementGain;
            walkSound.volume = walkVolume * strideGain * movementGain;
            if(runSound.isPlaying && (motor.MovementLocked || input.ModalOpen || !motor.isActiveAndEnabled))runSound.Stop();
            float tension=1-composure.Current/composure.Capacity;
            float nature=Hunting?0:1-.65f*tension;
            float calm = tower && tower.Aloft && !Hunting ? lookoutAmbience : 1;
            for(int i=0;i<beds.Length;i++){
                float target=i==3?insectVolume*nature:i==2?eerieVolume*(1+tension):bedVolume*(Hunting?.35f:1);
                beds[i].volume=Mathf.MoveTowards(beds[i].volume,target*calm,Time.deltaTime/Mathf.Max(.1f,fadeSeconds)*.2f);
            }
            owl.volume=Mathf.MoveTowards(owl.volume,wildlifeVolume*nature*calm,Time.deltaTime/Mathf.Max(.1f,fadeSeconds));
            if(Keyboard.current!=null && Keyboard.current.f2Key.wasPressedThisFrame){
                settingsOpen=!settingsOpen;input.SetModalOpen(settingsOpen);if(!settingsOpen)PlayerPrefs.Save();
            }
        }
        void ApplyGain(int i,float level)
        {
            levels[i]=Mathf.Clamp01(level);
            mixer.SetFloat(categories[i]+" Volume",level<=.0001f?-80:Mathf.Clamp(20*Mathf.Log10(level),-80,0));
        }
        void OnGUI()
        {
            if(!settingsOpen)return;
            GUILayout.BeginArea(new Rect(20,20,280,230),GUI.skin.box);GUILayout.Label("Volume   ·   F2 to close");
            for(int i=0;i<categories.Length;i++){
                GUILayout.Label(categories[i]);float value=GUILayout.HorizontalSlider(levels[i],0,1);
                if(!Mathf.Approximately(value,levels[i])){ApplyGain(i,value);PlayerPrefs.SetFloat("Forest."+categories[i],value);}
            }
            GUILayout.EndArea();
        }
        void OnDestroy(){if(motor!=null)motor.Moved-=Movement;if(flash!=null)flash.Switched-=Switch;if(settingsOpen)PlayerPrefs.Save();}
    }
}
