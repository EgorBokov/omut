using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class OmutGame {
    Material gun,powder;
    Mesh bodyModel,pumpModel,shellModel,gripModel,supportModel,loadingModel,pressModel,sleeveModel,cube,puff;
    Texture2D reticle;
    Vector3 weaponPos;
    Quaternion weaponRot;
    static Matrix4x4 TR(Vector3 p,Quaternion q)=>Matrix4x4.TRS(p,q,Vector3.one);
    Vector3 GunPoint(Vector3 v)=>weaponPos+weaponRot*v;
    Mesh PosePair(string first,string other,string folder="Range/"){
        byte[] source=OmutData.Read(folder+first+".bin"),end=OmutData.Read(folder+other+".bin");
        var raw=new float[source.Length/4];System.Buffer.BlockCopy(source,0,raw,0,source.Length);
        var m=new Mesh{name=first};OmutData.Upload(m,raw);
        var alt=new Vector3[raw.Length/10];var normal=new Vector3[alt.Length];System.Buffer.BlockCopy(end,0,raw,0,end.Length);
        for(int i=0;i<alt.Length;i++)alt[i]=new Vector3(raw[i*10],raw[i*10+1],raw[i*10+2]);
        for(int i=0;i<alt.Length;i++)normal[i]=new Vector3(raw[i*10+7],raw[i*10+8],raw[i*10+9]);
        m.SetUVs(1,alt);m.SetUVs(2,normal);m.UploadMeshData(true);return m;
    }
    void InitWeapon(){
        gun=ShaderMat("Shotgun");powder=ShaderMat("Powder");
        var metal=OmutData.Image("Range/metal.png",false);metal.filterMode=FilterMode.Bilinear;
        gun.SetTexture("atlas",metal);
        spent=ShaderMat("Shotgun");spent.SetTexture("atlas",metal);
        bodyModel=OmutData.Surface("Range/body");pumpModel=OmutData.Surface("Range/slide");
        shellModel=OmutData.Surface("Range/shell");sleeveModel=OmutData.Surface("Range/sleeve");
        gripModel=PosePair("grip","pull");supportModel=PosePair("support","open");loadingModel=PosePair("open","feed");pressModel=PosePair("feed","push");
        var data=new List<float>();
        for(int a=0;a<3;a++)foreach(int sign in new[]{-1,1}){
            var n=Vector3.zero;n[a]=sign;
            foreach(int corner in new[]{0,1,2,2,1,3}){
                var p=n*.5f;p[(a+1)%3]=(corner&1)-.5f;p[(a+2)%3]=(corner>>1)-.5f;
                data.AddRange(new float[]{p.x,p.y,p.z,0,0,22,1,n.x,n.y,n.z});
            }
        }
        cube=new Mesh{name="Hardware"};OmutData.Upload(cube,data.ToArray());
        puff=new Mesh{name="Smoke"};
        puff.vertices=new[]{new Vector3(-1,-1),new Vector3(1,-1),new Vector3(1,1),new Vector3(-1,1)};
        puff.triangles=new[]{0,1,2,0,2,3};
        reticle=new Texture2D(96,96,TextureFormat.RGBA32,true);
        for(int i=0;i<96;i++)for(int j=0;j<96;j++){
            float r=Abs(new Vector2(i-47.5f,j-47.5f).magnitude-36);
            reticle.SetPixel(i,j,r<3.6f?Color.white:new Color(0,0,0,.8f*(1-Ease(5,9,r))));
        }
        reticle.Apply();
        weaponAudio=Source();
        foreach(var name in new[]{"inside","outside","load","close","back","cloth","case","dry"}){
            var bytes=OmutData.Read("Range/"+name+".raw");
            var d=new float[bytes.Length/2];
            for(int i=0;i<d.Length;i++)d[i]=(short)(bytes[2*i]|bytes[2*i+1]<<8)/32768f;
            var clip=AudioClip.Create(name,d.Length,1,48000,false);clip.SetData(d,0);
            sounds[name]=new List<AudioClip>{clip};
        }
    }
    float Pump=>action==Action.Shot||action==Action.Chamber?Ease(.244f,.416f,age)*(1-Ease(.491f,.666f,age)):0;
    bool MoreShells=>!interrupt&&rounds+(age<.623f?1:0)<Capacity;
    float Load=>action!=Action.Loading?0:(repeatLoad?1:Ease(.015f,.33f,age))*(MoreShells?1:1-Ease(.73f,1.035f,age));
    float CheckGun=>action==Action.Inspect?Ease(0,.72f,age)*(1-Ease(2.79f,3.55f,age)):0;
    void GunPose(){
        float t=gunClock,s=Sin(steps*PI)*pace,bob=Cos(steps*2*PI)*pace;
        float check=CheckGun,l=Load,p=Pump,flip=Ease(1.63f,2.52f,age);
        float stow=action==Action.Equip?1-Ease(0,.46f,age):action==Action.Stow?Ease(0,.46f,age):0;
        var center=new Vector3(.139f,-.149f,.425f);
        var angles=new Vector3(-4,-10,-3);
        center=Vector3.Lerp(center,new Vector3(.091f,-.032f,.443f),check);
        angles=Vector3.Lerp(angles,new Vector3(-8+13*flip,-67+22*flip,-21+53*flip+4*Sin(age*3)),check);
        center=Vector3.Lerp(center,new Vector3(.119f,-.024f,.45f),l);
        angles=Vector3.Lerp(angles,new Vector3(-9,-52,-32),l);
        center+=new Vector3(s*.009f-sway.x,.002f*Sin(t*2.4f)+.0055f*bob-sway.y+.024f*kick+.027f*p-.48f*stow,-.068f*kick-.021f*p);
        angles+=new Vector3(-8.1f*kick-3*p+18*stow,1.3f*s+2*kick,-5*p+.82f*Sin(t*1.6f)+s*1.4f-16*stow);
        weaponPos=center;weaponRot=Quaternion.Euler(angles);
    }
    void WeaponDraw(bool reflected){
        float focal=1.64f*Min(1,aspect/1.25f);
        var lens=new Vector4(focal/aspect,focal);
        Matrix4x4 view=Matrix4x4.identity;
        if(!reflected){
            GL.Clear(true,false,Color.black);
        }else{
            // Same view-model pose seen from the camera behind the mirror.
            var world=TR(eye,Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0));
            view=world.inverse*Matrix4x4.Translate(new Vector3(2*MirrorX,0,0))*Matrix4x4.Scale(new Vector3(-1,1,1))*world;
            lens=new Vector4(zoom/aspect,zoom);
        }
        var g=view*TR(weaponPos,weaponRot);
        gun.SetVector("lens",lens);gun.SetFloat("pulse",1-Ease(.01f,.11f,smokeAge));
        gun.SetFloat("roomTone",reflected?.75f:Indoor?.9f:1);
        void Part(Mesh mesh,Matrix4x4 matrix,float blend=0,float shade=1){
            gun.SetMatrix("pose",matrix);gun.SetFloat("morph",blend);gun.SetFloat("shade",shade);Draw(gun,mesh);
        }
        void Box(float x,float y,float z,float w,float h,float len,float value){
            Part(cube,g*Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.identity,new Vector3(w,h,len)),0,value);
        }
        void Sleeve(Vector3 wrist,Vector3 elbow){
            var d=wrist-elbow;
            Part(sleeveModel,view*Matrix4x4.TRS(wrist,Quaternion.LookRotation(d,Vector3.up),new Vector3(1,1,d.magnitude/.4f)));
        }
        float pump=Pump,load=Load;
        float trigger=action==Action.Shot?1-Ease(.01f,.18f,age):0;
        gun.SetFloat("support",1-Ease(.02f,.15f,load));
        gun.SetFloat("handPosition",.234f-pump*.092f);
        Part(bodyModel,g);Part(pumpModel,g*Matrix4x4.Translate(Vector3.back*pump*.092f));
        // Exposed bolt and loading port, front bead, and ribbed shell carrier.
        Box(.017f,.026f,-.018f,.002f,.025f,.115f,.028f);
        Box(.019f,.026f,-.014f-pump*.077f,.003f,.021f,.088f,.58f);
        Box(.022f,.026f,-.055f-pump*.077f,.011f,.013f,.009f,.35f);
        Box(0,-.011f,.006f,.025f,.005f,.081f,.019f);
        Box(0,-.013f,.006f+.049f*load,.018f,.002f,.057f,.44f);
        Box(0,.046f,.479f,.004f,.007f,.009f,.85f);
        Box(-.018f,.016f,-.032f,.006f,.049f,.139f,.13f);
        for(int i=0;i<Capacity;i++){
            float z=-.082f+.025f*i;
            Box(-.022f,.016f,z,.004f,.043f,.022f,.035f);
            if(i<rounds)Part(shellModel,g*TR(new Vector3(-.03f,.017f,z),Quaternion.Euler(90,0,0)));
            Box(-.031f,.008f,z,.022f,.008f,.022f,.24f);
        }
        Part(gripModel,g,trigger);
        Sleeve(GunPoint(new Vector3(.041f,-.021f,-.234f)),new Vector3(.337f,-.411f,-.16f));
        float a=age;
        var rest=new Vector3(0,.003f,.234f-pump*.092f);
        // Let go first, then reach below the frame. Only change the grip
        // once the fingers are clear of the pump. Repeat from the low pose.
        float release=Ease(0,.14f,load),reach=Ease(.14f,.91f,load),cup=Ease(.46f,.91f,load);
        float pickup=repeatLoad?.104f:.245f;
        float lift=Ease(pickup,.509f,a),withdraw=Ease(.674f,1.019f,a);
        float up=lift*(1-withdraw),press=Ease(.506f,.646f,a)*(1-Ease(.674f,.78f,a));
        var carry=Vector3.Lerp(new Vector3(0,-.377f,.083f),new Vector3(0,-.026f,-.009f),up);
        carry.z+=.039f*Sin(PI*up)+.017f*press;
        carry.y+=.004f*press;
        var left=Vector3.Lerp(rest,carry,reach);
        left.y-=.072f*Sin(PI*Pow(Ease(.095f,.91f,load),.62f));
        // On the last shell retrace a shallow arc straight to the pump.
        if(action==Action.Loading&&!MoreShells&&a>.73f){
            float back=Ease(.73f,.966f,a);
            left=Vector3.Lerp(carry,rest,back);
            left.y+=back*(1-back)*.136f;
            cup=1-Ease(.78f,.905f,a);
            release=1-Ease(.965f,1.032f,a);
            reach=1-back;
        }
        var handRot=Quaternion.Euler(-8*reach*(1-up),0,5*reach*(1-up));
        var frame=g*TR(left,handRot);
        if(cup>=1)Part(pressModel,frame,press);
        else if(cup>0)Part(loadingModel,frame,cup);
        else Part(supportModel,frame,release);

        // The elbow follows the palm axis. Bound wrist deviation even when
        // the hand leaves the field of view, and avoid rolling at vertical.
        var joint=Vector3.Lerp(new Vector3(-.053f,-.087f,-.027f),new Vector3(-.019f,-.115f,-.012f),cup);
        var knuckles=Vector3.Lerp(new Vector3(.006f,-.0376f,.0005f),new Vector3(.01825f,-.04425f,.001f),cup);
        var wrist=GunPoint(left+handRot*joint);
        var axis=weaponRot*(handRot*(knuckles-joint).normalized);
        var dir=Vector3.RotateTowards(axis,(wrist-new Vector3(-.24f,-.43f,.079f)).normalized,.46f,0);
        var cuff=Quaternion.LookRotation(dir,Vector3.Cross(dir,Vector3.right));
        Part(sleeveModel,view*TR(wrist,cuff));
        if(action==Action.Loading&&a>=pickup&&a<.654f){
            // Rigid in the palm until contact. Slide with the thumb while
            // the four fingers relax underneath the receiver.
            var seat=Vector3.Lerp(Vector3.zero,new Vector3(0,.024f,.032f),press);
            Part(shellModel,frame*Matrix4x4.Translate(seat));
        }
        if(reflected)return;
        if(smokeAge>1.3f)return;
        powder.SetVector("lens",lens);
        void Cloud(Vector3 pt,float size,float strength,float seed){
            powder.SetVector("center",new Vector4(pt.x,pt.y,pt.z,size));powder.SetFloat("strength",strength);
            powder.SetFloat("seed",seed);powder.SetFloat("age",smokeAge);Draw(powder,puff);
        }
        float t=smokeAge;
        if(t<.083f)Cloud(GunPoint(new Vector3(0,.034f,.525f)),.157f,1-Ease(.01f,.083f,t),-1);
        for(int j=0;j<5;j++){
            var v=smokeStart+t*smokeDrift+new Vector3(.043f*Sin(4*t+2*j)*t,.05f*j*t,.035f*j);
            Cloud(Vector3.Lerp(GunPoint(new Vector3(0,.034f,.521f)),ToView(v),Ease(.011f,.24f,t)),.032f+.102f*t,.69f*(1-Ease(.03f,1.27f,t)),j+1);
        }
        if(t<.42f)Cloud(ToView(impact+Vector3.up*(t*(strikeWater?1.4f:.34f))),.08f+t*.71f,1-Ease(.09f,.42f,t),11);
    }
    Vector3 ToView(Vector3 point)=>Quaternion.Inverse(Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0))*(point-eye);
}
