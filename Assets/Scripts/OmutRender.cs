using UnityEngine;
using static UnityEngine.Mathf;
using static OmutData;

public partial class OmutGame {
    const float MirrorX=-3.115f;
    Material night,pines,blood,room,butcher,dither;
    Mesh[] forest;
    Mesh quad,lake,walls,door,tape,actor;
    OmutClip wakeClip,tapeClip,doorClip,hand,raise,arms,sleeve;
    RenderTexture frame,reflection,screen,memory;
    Texture2D logo,noise;
    int width,height;
    float aspect,zoom,blink=1,fade,opened,playback;
    Vector3 eye;
    Vector4 angles;
    Vector4[] waves=new Vector4[6];
    int waveIndex;
    Material ShaderMat(string name){
        var shader=Resources.Load<Shader>(name);
        if(!shader || !shader.isSupported)Debug.LogError("Shader unavailable: "+name);
        var m=new Material(shader);m.SetTexture("noiseMap",noise);return m;
    }
    void InitGraphics(){
        var rng=new System.Random(1984);
        var bytes=new byte[65536];rng.NextBytes(bytes);
        noise=new Texture2D(256,256,TextureFormat.R8,false);
        noise.LoadRawTextureData(bytes);noise.Apply(false,true);
        night=ShaderMat("Night");pines=ShaderMat("Pines");blood=ShaderMat("Blood");
        room=ShaderMat("Room");butcher=ShaderMat("Butcher");dither=ShaderMat("Dither");
        pines.SetTexture("leaves",Image("trees.png"));
        room.SetTexture("album",Image("album.png"));room.SetFloat("glassX",MirrorX);
        butcher.SetTexture("kraft",Image("kraft.jpg"));butcher.SetTexture("steel",Image("steel.jpg"));butcher.SetTexture("apron",Image("canvas.jpg"));
        quad=new Mesh{name="Screen"};quad.vertices=new[]{new Vector3(-1,-1,0),new Vector3(3,-1,0),new Vector3(-1,3,0)};
        quad.triangles=new[]{0,1,2};
        logo=Image("logo.png",false);forest=Forest();lake=Surface("lake");actor=Actor();
        walls=Surface("room");door=Surface("door");tape=Surface("tape");
        wakeClip=new OmutClip("wake");tapeClip=new OmutClip("tape");doorClip=new OmutClip("door");
        hand=new OmutClip("hand");raise=new OmutClip("handLift");arms=new OmutClip("arm");sleeve=new OmutClip("armLift");
        memory=Target(720,450,0);
        room.SetTexture("video",memory);
        for(int i=0;i<6;i++)waves[i]=Vector4.one*-80;
    }
    RenderTexture Target(int w,int h,int depth){
        var rt=new RenderTexture(w,h,depth,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        rt.wrapMode=TextureWrapMode.Clamp;rt.Create();return rt;
    }
    void Resize(){
        aspect=(float)Screen.width/Max(Screen.height,1);
        int h=Clamp(Screen.height/2,320,590),w=Max(2,RoundToInt(h*aspect));
        if(w==width&&h==height)return;
        width=w;height=h;
        Release(frame);Release(reflection);Release(screen);
        frame=Target(w,h,24);reflection=Target(w,h,24);screen=Target(w,h,0);
        screen.filterMode=FilterMode.Point;blood.SetTexture("reflection",reflection);dither.SetTexture("frame",frame);
    }
    void Release(RenderTexture r){if(r){r.Release();Destroy(r);}}
    void Common(Material m,float mirror=1,bool glass=false){
        m.SetVector("eye",glass?new Vector3(2*MirrorX-eye.x,eye.y,eye.z):eye);
        m.SetVector("rot",angles);m.SetVector("lens",new Vector4(zoom/aspect,zoom));
        m.SetVector("res",new Vector4(width,height));m.SetFloat("time",clock);m.SetFloat("mirror",mirror);
    }
    static void Draw(Material mat,Mesh mesh,int part=0){
        if(mesh.vertexCount==0)return;
        mat.SetPass(0);Graphics.DrawMeshNow(mesh,Matrix4x4.identity,part);
    }
    static Matrix4x4 Basis(float h,float tilt=0)=>Matrix4x4.Rotate(Quaternion.Euler(-tilt*Rad2Deg,h*Rad2Deg,0));
    void DrawActor(bool glass,float sign){
        Common(butcher,sign,glass);
        butcher.SetFloat("proximity",glass?Ease(2.78f,1.06f,pos.x-MirrorX):1);
        butcher.SetMatrix("headRotation",Basis(yaw,pitch*.92f));
        if(glass){
            butcher.SetVector("chase",Vector4.zero);butcher.SetVector("anchor",eye);
            butcher.SetMatrix("bodyRotation",Basis(yaw-.027f*Sin(steps*PI)*pace));
            butcher.SetVector("stride",new Vector3(0,.15f*Sin(steps*PI)*pace,.08f*Cos(steps*PI)*pace));
        }else{
            Vector3 at=pos+Forward(attackDir)*distance;at.y=Max(-.44f,Ground(at));
            butcher.SetVector("anchor",at);
            butcher.SetVector("chase",new Vector4(sign,cycle*2*PI,Ease(2.7f,3.01f,timer),distance));
            butcher.SetMatrix("bodyRotation",Basis(attackDir+PI));
        }
        Draw(butcher,actor);if(!glass)Draw(butcher,actor,1);
    }
    void WoodsPass(float sign){
        Graphics.SetRenderTarget(sign>0?frame:reflection);GL.Clear(true,true,Color.black);
        Common(night,sign);Draw(night,quad);
        Common(pines,sign);
        bool hunting=phase==Stage.Hunt;
        pines.SetFloat("dread",hunting?Ease(.38f,1.77f,timer):0);
        pines.SetVector("pursuit",new Vector4(Sin(attackDir),Cos(attackDir),startDist,distance));
        pines.SetVector("shore",new Vector4(site.x,site.z,Sin(shoreYaw),Cos(shoreYaw)));
        pines.SetFloat("evidence",secondVisit?1:0);
        pines.SetFloat("bladeShadow",hasKnife?0:phase==Stage.Discovery?1-Ease(2.85f,3.55f,timer):1);
        pines.SetPass(0);
        var axis=Forward(yaw);float limit=Cos(Atan(aspect/zoom)+.13f);
        foreach(var m in forest){
            var v=m.bounds.center-eye;v.y=0;
            if(v.sqrMagnitude>140*140||Vector3.Dot(v,axis)<v.magnitude*limit-m.bounds.extents.magnitude-Abs(Sin(pitch))*19)continue;
            Graphics.DrawMeshNow(m,Matrix4x4.identity,0);
        }
        if(secondVisit)DrawShore(sign);
        if(hunting)DrawActor(false,sign);
        DrawCases(sign);
        if(sign>0){Common(blood);blood.SetVectorArray("ripples",waves);Draw(blood,lake);}
    }
    OmutClip gesture,otherArm,cut;
    void InteriorPass(bool glass){
        Graphics.SetRenderTarget(glass?reflection:frame);GL.Clear(true,true,Color.black);
        Common(room,glass?-1:1,glass);
        room.SetTexture("reflection",glass?(Texture)Texture2D.blackTexture:reflection);
        room.SetFloat("power",1);room.SetFloat("playback",playback);room.SetFloat("opened",opened);
        room.SetVector("pointPos",Vector4.zero);room.SetMatrix("pose",Matrix4x4.identity);
        Draw(room,walls);
        DrawCases(glass?-1:1);
        if(phase!=Stage.Door)Draw(room,door);
        if(!secondVisit&&phase!=Stage.Tape)Draw(room,tape);
        if(cut!=null)Draw(room,cut.mesh);
        if(phase==Stage.Room){
            if(glass)DrawActor(true,-1);
            room.SetMatrix("pose",Basis(yaw,pitch*reach));room.SetVector("pointPos",eye);
            if(!Armed&&(glass||reach>.01f))Draw(room,gesture.mesh);
            if(glass){if(Armed)WeaponDraw(true);else Draw(room,otherArm.mesh);}
        }
    }
    void OnPostRender(){
        if(phase==Stage.Eyes){DrawEpilogue();return;}
        if(!Drawing)return;
        Resize();
        var old=RenderTexture.active;
        bool inside=Indoor;
        eye=pos;eye.y+=inside?.004f*Sin(clock*1.63f)+.026f*pace*Sin(steps*PI):.007f*Sin(clock*1.72f)+.049f*pace*Sin(steps*PI);
        float h=yaw+(phase==Stage.Hunt?shake*Sin(clock*35):0);
        float p=pitch;
        if(Armed){GunPose();p+=kick*.047f;h+=kick*(.009f+.004f*Sin(gunClock*27));}
        angles=new Vector4(Sin(h),Cos(h),Sin(p),Cos(p));
        if(inside){
            zoom=projection*Clamp(aspect*1.02f,.59f,1);
            Vector3 to=new Vector3(MirrorX-pos.x,0,-.212f-pos.z);
            if(Vector3.Dot(to,Forward(yaw))>-.78f)InteriorPass(true);
            InteriorPass(false);
        }else{
            zoom=(aspect<1?1.31f:1.75f)-pace*.062f+(phase==Stage.Hunt?.22f*Ease(.28f,1.9f,timer):0);
            WoodsPass(-1);WoodsPass(1);
            if(phase==Stage.Woods && travel==0 && pos.z<1)Graphics.Blit(frame,memory);
        }
        if(Armed)WeaponDraw(false);
        Graphics.SetRenderTarget(screen);
        Common(dither);dither.SetFloat("opening",blink);dither.SetFloat("dark",fade);dither.SetFloat("fear",shake*36f);
        Draw(dither,quad);
        Graphics.SetRenderTarget(old);
    }
}
