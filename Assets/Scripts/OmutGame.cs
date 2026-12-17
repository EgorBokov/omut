using UnityEngine;
using UnityEngine.Video;
using static UnityEngine.Mathf;
using System.IO;

[RequireComponent(typeof(Camera),typeof(AudioListener))]
public partial class OmutGame: MonoBehaviour {
    public enum Stage {Intro,Menu,Woods,Discovery,Hunt,Black,Wake,Room,Tape,Door,Final,Eyes}
    public Stage phase{get;private set;}
    [Range(.2f,4f)]public float mouseSensitivity=1;
    public bool playIntro=true;
    public float walkingSpeed=2.32f,sprintSpeed=4.72f;
    bool Indoor=>phase>=Stage.Wake&&phase<=Stage.Door;
    bool ForestScene=>phase==Stage.Woods||phase==Stage.Discovery||phase==Stage.Hunt;
    bool Drawing=>Indoor||phase==Stage.Menu||ForestScene;
    bool Control=>phase==Stage.Woods||phase==Stage.Room;
    float clock,timer,steps,pace,travel,yaw,pitch,projection,cycle,distance,attackDir,startDist,shake,turnFrom,lookFrom,reach,gestureTime;
    Vector3 pos,velocity,cutFrom;
    float cutYaw,cutPitch;
    Vector3[] obstacles;
    int beat,target;
    bool autoLook,paused,muted;
    Vector2 hint;
    VideoPlayer movie;
    static float Ease(float a,float b,float x){float q=Clamp01((x-a)/(b-a));return q*q*(3-2*q);}
    static Vector3 Forward(float a)=>new Vector3(Sin(a),0,Cos(a));
    static float Wrap(float a)=>Atan2(Sin(a),Cos(a));
    static float Coast(Vector3 p){
        float x=p.x-2,z=46-p.z,a=Atan2(x,z);
        return Sqrt(x*x+z*z)-33.8f-1.6f*Sin(a*5)-.87f*Sin(a*8+.4f)-.46f*Sin(a*15-.62f);
    }
    static float Ground(Vector3 p){
        float x=p.x,z=p.z,d=Coast(p),f=Ease(0,12,d);
        float b=Ease(1.05f,4.2f,Abs(x-1.06f*Sin(z*.32f)-.37f*Sin(z*.72f))+Max(0,z-15)*.64f);
        return d<0?Max(-2.8f,d*.195f):.166f*Min(19,d)+.47f*f+f*((.34f*Sin(x*.52f+z*.16f)+.28f*Sin(z*.6f-x*.35f)+.12f*Sin(1.3f*x+.24f*z)+.61f)*b+.14f*Cos(.6f*z)+.035f*Sin(2.4f*x+z*2.7f))+Ease(13,40,d)*(2.5f+1.6f*Sin(z*.17f+.08f*x)+.7f*Cos(.42f*x));
    }
    void Start(){
        Debug.Log($"OMUT build {Application.version} {Application.buildGUID}");
        QualitySettings.vSyncCount=1;Application.targetFrameRate=90;
        var cam=GetComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.cullingMask=0;
        var r=OmutData.Read("obstacles.bin");obstacles=new Vector3[r.Length/12];
        using(var f=new BinaryReader(new MemoryStream(r)))for(int j=0;j<obstacles.Length;j++){
            float x=f.ReadSingle(),z=f.ReadSingle();obstacles[j]=new Vector3(x,f.ReadSingle(),z);
        }
        InitGraphics();InitSound();InitUI();ReadCheck();
        ResetStory(true);
#if UNITY_EDITOR
        int preview=UnityEditor.SessionState.GetInt("OmutStart",0);
        UnityEditor.SessionState.EraseInt("OmutStart");
        if(preview>0){
            if(preview==1){pos=new Vector3(0,1.63f,11.8f);SetStage(Stage.Woods);}
            else if(preview==2){SetStage(Stage.Wake);Cutscene(0);}
            else{
                SetStage(Stage.Room);
                if(preview==4){pos.x=-2.52f;yaw=-PI*.5f;pitch=-.052f;}
                if(preview==5){pos.x=2.21f;pos.z=2.51f;pitch=-.42f;autoLook=false;}
                RoomStep(0);
            }
            return;
        }
#endif
        if(playIntro&&take==null){
            SetStage(Stage.Intro);
            movie=gameObject.AddComponent<VideoPlayer>();movie.playOnAwake=false;
            movie.source=VideoSource.Url;movie.url=OmutData.PathOf("intro.mp4");
            movie.renderMode=VideoRenderMode.APIOnly;movie.audioOutputMode=VideoAudioOutputMode.Direct;
            movie.loopPointReached+=_=>Menu();movie.errorReceived+=(_,msg)=>{Debug.LogWarning(msg);Menu();};if(checking)movie.SetDirectAudioMute(0,true);movie.Play();
        }
    }
    void Menu(){if(phase!=Stage.Intro)return;if(movie)movie.Stop();SetStage(Stage.Menu);}
    void Capture(bool on){
        if(checking)return;
        Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!on;
    }
    void ResetStory(bool menu=false,bool second=false){
        secondVisit=second;hasKnife=false;
        if(second)PrepareShore();
        pos=Vector3.zero;pos.y=1.62f+Ground(pos);yaw=0;pitch=-.096f;
        steps=pace=travel=shake=cycle=opened=playback=fade=reach=gestureTime=0;
        for(int i=0;i<6;i++)waves[i]=Vector4.one*-80;
        blink=1;projection=1.585f;SetStage(menu?Stage.Menu:Stage.Woods);
    }
    void SetStage(Stage s){
        phase=s;timer=0;target=0;cut=null;velocity=Vector3.zero;pace=0;
        Capture(s!=Stage.Intro&&s!=Stage.Menu&&s!=Stage.Eyes);
        if(s==Stage.Black||s==Stage.Final)StartText(s==Stage.Final);
        if(s==Stage.Room){atGlass=false;autoLook=true;steps=0;reach=gestureTime=0;blink=1;projection=1.585f;pos=new Vector3(0,1.531f,-.104f);yaw=0;pitch=-.268f;}
        AudioStage(s);
        Debug.Log("OMUT "+s);
    }
    void OnApplicationFocus(bool focus){
        if(checking)return;
        paused=!focus;velocity=Vector3.zero;AudioListener.pause=paused;
        if(!focus)Capture(false);else if(Control&&!panel)Capture(true);
        if(movie&&phase==Stage.Intro){if(focus)movie.Play();else movie.Pause();}
    }
    void OnDestroy(){DisposeCases();Capture(false);AudioListener.pause=false;AudioListener.volume=1;Release(frame);Release(reflection);Release(screen);Release(memory);Release(watch);Release(horizontal);Release(composite);}
    static float Key(KeyCode c)=>Input.GetKey(c)?1:0;
    void Update(){
        if(paused)return;
        float dt=Min(.065f,Time.unscaledDeltaTime);
        if(checking&&phase!=Stage.Intro)dt=1f/30;
        if(Input.GetKeyDown(KeyCode.M)){
            muted=!muted;AudioListener.volume=muted?0:1;if(movie&&movie.isPrepared&&movie.audioTrackCount>0)movie.SetDirectAudioMute(0,muted);
        }
        if(RangeInput())return;
        if(Input.GetKeyDown(range?KeyCode.F11:KeyCode.F))Screen.fullScreen=!Screen.fullScreen;
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(phase==Stage.Intro){Menu();return;}
            if(Control){Capture(false);velocity=Vector3.zero;return;}
        }
        timer+=dt;clock+=dt;
        if(take!=null)RecordStep();else if(checking)CheckStep();
        Wind(dt);
        switch(phase){
            case Stage.Intro:
                if((timer>12&&(!movie||!movie.isPlaying))||Input.GetKeyDown(KeyCode.Space))Menu();break;
            case Stage.Menu:
                if(Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)
                    ||Key(KeyCode.W)+Key(KeyCode.A)+Key(KeyCode.S)+Key(KeyCode.D)
                    +Key(KeyCode.UpArrow)+Key(KeyCode.DownArrow)+Key(KeyCode.LeftArrow)+Key(KeyCode.RightArrow)>0)
                    SetStage(Stage.Woods);
                break;
            case Stage.Room:case Stage.Woods:
                if(!checking){
                    if(Cursor.lockState!=CursorLockMode.Locked&&Input.GetMouseButtonDown(0)){Capture(true);return;}
                    if(!range&&phase==Stage.Woods&&Input.GetKeyDown(KeyCode.R)){ResetStory(second:secondVisit);break;}
                    bool locked=Cursor.lockState==CursorLockMode.Locked;
                    float mx=locked?Input.GetAxisRaw("Mouse X")*.022f*mouseSensitivity:0;
                    float my=locked?Input.GetAxisRaw("Mouse Y")*.022f*mouseSensitivity:0;
                    if(range&&locked)WeaponInput(Input.GetMouseButtonDown(0),Input.GetKeyDown(KeyCode.F),Input.GetKeyDown(KeyCode.R),Input.GetKeyDown(KeyCode.Q),new Vector2(mx,my));
                    if(Abs(my)>.00001f)autoLook=false;
                    yaw=Wrap(yaw+mx+1.72f*dt*(Key(KeyCode.RightArrow)-Key(KeyCode.LeftArrow)));
                    pitch=Clamp(pitch+my,-1.27f,1.18f);
                    Move(dt,Key(KeyCode.W)+Key(KeyCode.UpArrow)-Key(KeyCode.S)-Key(KeyCode.DownArrow),Key(KeyCode.D)-Key(KeyCode.A),Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                }
                if(range)WeaponStep(dt);
                if(phase==Stage.Room)RoomStep(dt);
                break;
            case Stage.Discovery:Discovery(dt);break;
            case Stage.Hunt:Hunt();break;
            case Stage.Wake:case Stage.Tape:case Stage.Door:Cutscene(dt);break;
            case Stage.Black:case Stage.Final:TypeStep();break;
            case Stage.Eyes:
                UpdateEpilogue();
                break;
        }
    }
    static readonly Vector4[] blocks={
        new(-1.12f,.658f,.505f,1.799f),new(-1.094f,1.094f,2.139f,3.54f),new(-.751f,.751f,-1.749f,-.245f),
        new(-3.34f,-2.16f,.625f,3.26f),new(-3.34f,-2.535f,-1.23f,.626f),new(2.539f,3.43f,-.93f,1.246f),
        new(-2.928f,-.873f,-2,-1.141f),new(2.171f,3.151f,-1.7f,-.83f),new(-1.81f,-1.226f,2.756f,3.33f),new(2.65f,3.33f,1.316f,1.987f)
    };
    void Move(float dt,float f,float a,bool sprint){
        bool wet=!Indoor&&Coast(pos)<0;
        float speed=Indoor?(sprint?2.16f:1.41f):wet?1.68f:sprint?sprintSpeed:walkingSpeed;
        float k=1-Exp(-dt*13);
        var dir=Vector3.ClampMagnitude(Forward(yaw)*f+Forward(yaw+PI/2)*a,1);
        velocity=dir.sqrMagnitude==0?Vector3.zero:Vector3.Lerp(velocity,speed*dir,k);
        var old=pos;pos+=velocity*dt;
        if(Indoor){
            pos.x=Clamp(pos.x,-3.01f,3.01f);pos.z=Clamp(pos.z,-1.705f,pos.x>1.45f?2.656f:3.015f);
            foreach(var b in blocks){
                if(pos.x<=b.x||pos.x>=b.y||pos.z<=b.z||pos.z>=b.w)continue;
                if(old.x<=b.x)pos.x=b.x;else if(old.x>=b.y)pos.x=b.y;
                else if(old.z<=b.z)pos.z=b.z;else if(old.z>=b.w)pos.z=b.w;else pos=old;
            }
        }else{
            foreach(var o in obstacles){
                float x=pos.x-o.x,z=pos.z-o.z,r=o.y+.24f;
                if(x*x+z*z>=r*r)continue;
                float scale=r/Max(.001f,Sqrt(x*x+z*z));pos.x=o.x+x*scale;pos.z=o.z+z*scale;
            }
            var centre=new Vector3(2,pos.y,46);pos=centre+Vector3.ClampMagnitude(pos-centre,63);
        }
        float delta=(old-pos).magnitude,prev=Floor(steps);
        steps+=delta/(Indoor?.73f:wet?.71f:sprint?1.18f:.91f);
        pace=Lerp(pace,Min(1.25f,delta/dt/(Indoor?1.5f:2.5f)),k);
        if(!Indoor){
            float ground=Ground(pos);
            pos.y=Lerp(pos.y,Max(1.62f+ground,.83f),1-Exp(-dt*14));
            if(ground<0&&!wet){Cue("splash");Ring(pos);}
            travel=ground<0?travel+delta:0;
            if(!range){
                if(secondVisit&&!hasKnife){if(ApproachShore())return;}
                else if(secondVisit?ground<-.07f:travel>=3.2f&&Coast(pos)<-1.42f){Ambush();return;}
            }
        }
        if(Floor(steps)>prev){Cue(wet?"splash":Indoor?"floor":"step",wet?.78f:Indoor?.86f:sprint?1.26f:1);if(wet)Ring(pos);}
    }
    void Ring(Vector3 p,float strength=1.6f){waves[waveIndex++%6]=new Vector4(p.x,p.z,clock,strength);}
    void FindClearing(){
        float baseAngle=Atan2(pos.x-2,pos.z-46),best=-100;
        for(int i=-45;i<=45;i++){
            float h=baseAngle+i*.021f,clear=18;
            var axis=Forward(h);
            foreach(var o in obstacles){
                float x=o.x-pos.x,z=o.z-pos.z,d=x*axis.x+z*axis.z;
                if(d>0&&Abs(x*axis.z-z*axis.x)<o.y+.57f)clear=Min(clear,d-1.05f);
            }
            float score=clear-Abs(i)*.041f+Min(2,Ground(pos+axis*clear));
            if(score>best){best=score;attackDir=h;startDist=clear;}
        }
    }
    void Ambush(){
        FindClearing();
        turnFrom=yaw;lookFrom=pitch;distance=startDist;cycle=0;beat=0;
        SetStage(Stage.Hunt);Cue("turn");
    }
    void Hunt(){
        float k=Ease(.14f,1.84f,timer),t=Max(0,timer-2.7f);
        distance=startDist-2.56f*t-1.49f*t*t;cycle=t*1.54f+.172f*t*t;
        if(distance<.65f){shake=0;Cue("snap");SetStage(Stage.Black);return;}
        var p=pos+Forward(attackDir)*distance;float g=Ground(p);
        if(FloorToInt(cycle*2+.21f)>beat){beat++;Cue(g<.06f?"splash":"chase",.47f+1.42f*Pow(1-distance/startDist,2));if(g<.06f)Ring(p);}
        shake=.024f*Ease(10,.5f,distance);
        yaw=turnFrom+k*Wrap(attackDir-turnFrom);
        float y=Max(g,-.44f)+1.49f+.42f*Ease(6,.65f,distance);
        pitch=Lerp(lookFrom,Atan2(y-pos.y,distance-.27f*Ease(4,.6f,distance)),k)+Sin(k*PI)*.084f+shake*.45f*Sin(clock*47);
    }
    bool atGlass;
    void RoomStep(float dt){
        float d=pos.x-MirrorX,look=-Sin(yaw),side=Abs(pos.z+.212f);
        if(autoLook){
            float near=Ease(2.07f,.95f,d)*Ease(.48f,.92f,look)*Ease(1.1f,.5f,side);
            float dip=Ease(1.23f,.66f,new Vector2(pos.x,1.148f-pos.z).magnitude)*Ease(.6f,.96f,Cos(yaw));
            pitch=Lerp(pitch,Lerp(-.268f-.34f*dip,-.052f,near),1-Exp(-dt*9));
        }
        // A Schmitt trigger prevents flicker near the boundary. Distance selects
        // a goal, never a partial pose. Reversals keep their current progress.
        if(Armed)atGlass=false;
        else if(!atGlass)atGlass=d<1.04f&&side<.57f&&look>.77f&&Abs(pitch)<.62f;
        else if(d>1.24f||side>.74f||look<.59f||Abs(pitch)>.82f)atGlass=false;
        reach=MoveTowards(reach,atGlass?1:0,dt/0.80f);
        if(reach<=0)gestureTime=0;
        if(reach>=1)gestureTime+=dt;
        float cycleTime=PingPong(gestureTime,6);
        float blend=Ease(.68f,1,reach);
        gesture=raise;otherArm=sleeve;
        gesture.Sample(reach,hand,cycleTime,blend);
        otherArm.Sample(reach,arms,cycleTime,blend);
        target=0;
        if(range)return;
        if(!secondVisit&&Anchor(new Vector3(0,.823f,1.148f),1.22f))target=1;
        else if(Anchor(new Vector3(2.423f,1.111f,3.197f),1.27f))target=2;
        if(target!=0&&Input.GetKeyDown(KeyCode.E))Interact();
    }
    bool Anchor(Vector3 at,float range){
        Vector3 v=at-pos;
        if(v.x*v.x+v.z*v.z>range*range)return false;
        v=Quaternion.Inverse(Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0))*v;
        if(v.z<.05f)return false;
        hint=new Vector2(Screen.width/2f,Screen.height/2f)+new Vector2(v.x,-v.y)*(Screen.height*.5f*projection/v.z);
        return hint.x>18&&hint.x<Screen.width-18&&hint.y>18&&hint.y<Screen.height-18;
    }
    void Interact(){
        if(target==0||(secondVisit&&target==1))return;
        cutFrom=pos;cutYaw=yaw;cutPitch=pitch;
        SetStage(target==1?Stage.Tape:Stage.Door);
        Cutscene(0);
    }
    void Cutscene(float dt){
        bool wake=phase==Stage.Wake,taping=phase==Stage.Tape;
        cut=wake?wakeClip:taping?tapeClip:doorClip;
        cut.Sample(timer);var s=cut.pose;
        pos=new Vector3(s[0],s[1],s[2]);yaw=s[3];pitch=s[4];projection=s[5];blink=s[6];fade=s[7];opened=s[8];playback=s[9];
        if(!wake){
            float k=Ease(0,taping?.92f:1.03f,timer);
            pos=Vector3.Lerp(cutFrom,pos,k);yaw=cutYaw+Wrap(yaw-cutYaw)*k;pitch=Lerp(cutPitch,pitch,k);
        }
        void Hit(float at,string sound){if(timer>=at&&timer-dt<at)Cue(sound);}
        if(wake){
            Hit(1.54f,"breath");Hit(4.21f,"chair");
            if(timer>=6.11f){SetStage(Stage.Room);RoomStep(0);}
        }else if(taping){
            Hit(1.917f,"pickup");Hit(4.367f,"pickup");Hit(6.39f,"floor");Hit(7.217f,"floor");Hit(8.94f,"click");Hit(9.35f,"slot");Hit(9.77f,"static");
            if(timer>=11.58f)ResetStory(second:true);
        }else{
            Hit(1.74f,"click");Hit(2.116f,"latch");Hit(2.304f,"creak");Hit(3.8f,"floor");
            if(timer>=4.6f)SetStage(Stage.Final);
        }
    }
}
