using UnityEngine;
using static UnityEngine.Mathf;

// The second passage begins only when the first tape has finished playing.
public partial class OmutGame {
    bool secondVisit,hasKnife;
    Vector3 site;
    float shoreYaw,emptyYaw;
    Mesh kitchenKnife,faceMask,knifeHand,knifeSleeve;
    Material evidence,skin;
    AudioSource tension;
    const float TurnBack=12.35f,DiscoveryEnd=14.1f;

    void PrepareShore(){
        site=new Vector3(0,0,11.3f);
        shoreYaw=0;
        if(evidence)return;
        evidence=ShaderMat("Shore");evidence.SetTexture("kraft",OmutData.Image("kraft.jpg"));
        skin=ShaderMat("Shotgun");skin.SetFloat("roomTone",1);skin.SetFloat("casePlane",.075f);
        faceMask=OmutData.Surface("Shore/face");kitchenKnife=OmutData.Surface("Shore/knife");
        knifeHand=PosePair("reach","grasp","Shore/");
        knifeSleeve=OmutData.Surface("Range/sleeve");
        byte[] raw=OmutData.Read("Shore/absence.raw");
        float[] samples=new float[raw.Length/2];
        for(int i=0;i<samples.Length;i++)samples[i]=(short)(raw[i*2]|raw[i*2+1]<<8)/32768f;
        tension=Source();
        tension.clip=AudioClip.Create("Absence",samples.Length,1,32000,false);
        tension.clip.SetData(samples,0);tension.volume=.67f;
    }

    bool ApproachShore(){
        var groundPos=new Vector3(pos.x,0,pos.z);
        float coast=Coast(pos);
        // Keep the main trail fixed. On a detour, place the encounter on the
        // section of dry bank the player approaches, before reaching water.
        if(coast<6 && ((site-groundPos).sqrMagnitude>30 || (coast<2.9f&&(site-groundPos).sqrMagnitude>3.5f))){
            shoreYaw=Atan2(2-pos.x,46-pos.z);
            site=groundPos+Forward(shoreYaw)*(coast-1.65f);
        }
        if((site-groundPos).sqrMagnitude>1.86f*1.86f&&coast>2.65f)return false;
        cutFrom=pos;cutYaw=yaw;cutPitch=pitch;
        SetStage(Stage.Discovery);
        FindClearing();emptyYaw=attackDir;
        tension.Play();
        return true;
    }

    // Sample the same diagonal and spacing as the triangles in forest.gz.
    static float BankHeight(Vector3 p){
        const float h=.5625f;
        float x=Floor(p.x/h)*h,z=Floor(p.z/h)*h;
        float u=(p.x-x)/h,v=(p.z-z)/h;
        float a=Ground(new Vector3(x,0,z)),b=Ground(new Vector3(x+h,0,z+h));
        float c=Ground(new Vector3(u>v?x+h:x,0,u>v?z:z+h));
        return a*(1-Max(u,v))+b*Min(u,v)+c*Abs(u-v);
    }
    void Discovery(float dt){
        float t=timer;
        float close=Ease(0,1.42f,t),bend=Ease(.46f,1.9f,t),rise=Ease(3.21f,4.87f,t);
        float turn=Ease(7.43f,9.01f,t),back=Ease(TurnBack,DiscoveryEnd,t);
        var forward=Forward(shoreYaw);
        var stand=site-forward*.57f;
        stand.y=Ground(stand)+1.62f;
        var crouch=site-forward*.484f;
        crouch.y=BankHeight(site)+.567f;
        pos=Vector3.Lerp(Vector3.Lerp(cutFrom,stand,close),crouch,bend*(1-rise));
        pos.y+=.005f*Sin(t*2.7f);
        yaw=cutYaw+Wrap(shoreYaw-cutYaw)*close+Wrap(emptyYaw-shoreYaw)*(turn-back);
        pitch=Lerp(cutPitch,-.47f,close);
        pitch=Lerp(pitch,-.884f,bend);
        pitch=Lerp(pitch,-.11f,rise);
        pitch+=.056f*Sin(turn*PI)-.042f*Sin(back*PI);
        pitch=Lerp(pitch,-.075f,turn*(1-back));
        if(t>=.43f&&t-dt<.43f)Cue("step",.81f);
        if(t>=1.13f&&t-dt<1.13f)Cue("step",.55f);
        if(t>=2.91f&&t-dt<2.91f)Cue("pickup");
        if(t>=7.48f&&t-dt<7.48f)Cue("turn",.68f);
        if(t>=DiscoveryEnd){
            hasKnife=true;travel=0;yaw=shoreYaw;SetStage(Stage.Woods);
        }
    }

    // The hand closes around one persistent knife. The transform goes from
    // terrain space to camera space only after the fingertips reach the hilt.
    void DrawShore(float sign){
        bool discover=phase==Stage.Discovery;
        float t=discover?timer:hasKnife?DiscoveryEnd:0;
        var camera=Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0);
        var view=TR(eye,camera).inverse*Matrix4x4.Scale(new Vector3(1,sign,1));
        var terrain=Quaternion.Euler(0,shoreYaw*Rad2Deg,0);
        Vector3 Bank(float x,float z){
            Vector3 p=site+terrain*new Vector3(x,0,z);
            p.y=BankHeight(p);return p;
        }
        var normal=Vector3.Cross(Bank(0,.15f)-Bank(0,-.15f),Bank(.15f,0)-Bank(-.15f,0)).normalized;
        var level=Quaternion.FromToRotation(Vector3.up,normal)*terrain;
        var lens=new Vector4(zoom/aspect,zoom);
        evidence.SetVector("lens",lens);
        void ObjectAt(Mesh m,int kind,Matrix4x4 pose){
            evidence.SetFloat("item",kind);
            evidence.SetMatrix("pose",pose);
            Draw(evidence,m);
        }
        if((site-eye).sqrMagnitude<35*35){
            ObjectAt(actor,1,view*TR(Bank(-.215f,.104f)+normal*.016f,level*Quaternion.Euler(-85,161,0)));
            ObjectAt(faceMask,2,view*TR(Bank(.078f,.119f)+normal*.073f,level*Quaternion.Euler(-56,198,0)));
        }
        if(phase==Stage.Hunt&&timer>.53f)return;
        float up=Ease(3.09f,4.48f,t),roll=Ease(4.79f,5.94f,t),lower=Ease(6.11f,7.77f,t);
        float leave=phase==Stage.Hunt?Ease(0,.52f,timer):0;
        float close=Ease(2.77f,3.23f,t);
        var home=Bank(.165f,-.132f)+normal*(.013f+.035f*Ease(2.78f,3.16f,t));
        var flat=level*Quaternion.Euler(0,-68,90);
        var held=Vector3.Lerp(new Vector3(.121f,-.024f,.389f),new Vector3(.079f,-.035f,.362f),roll);
        held=Vector3.Lerp(held,new Vector3(.176f,-.158f,.377f),lower);
        held.x+=.008f*Sin(steps*PI)*pace;
        held.y+=.005f*Sin(clock*2.3f)+.008f*Cos(steps*PI*2)*pace-.26f*leave;
        var wristTurn=Quaternion.Slerp(Quaternion.Euler(-21,-65,22),Quaternion.Euler(-28,-46,-39),roll);
        wristTurn=Quaternion.Slerp(wristTurn,Quaternion.Euler(-27,-24,8),lower);
        var centre=Vector3.Lerp(home,eye+camera*held,up)+Vector3.up*(.20f*Sin(PI*up));
        var q=Quaternion.Slerp(flat,camera*wristTurn,up);
        ObjectAt(kitchenKnife,3,view*TR(centre,q));
        if(t<1.96f||sign<0)return;
        float reachIn=Ease(1.96f,2.88f,t);
        // Approach from the camera, then cross the handle in its own frame.
        // Keep the curled fingertips above the grip until they clear its far edge.
        var approach=Vector3.Lerp(camera*new Vector3(.313f,-.257f,-.225f),
            flat*new Vector3(0,.19f,-.418f),Ease(.05f,.55f,reachIn));
        var gap=approach*(1-reachIn)+normal*(.054f*Sin(PI*reachIn)+.025f*(1-close));
        var grip=view*TR(centre+gap,q);
        skin.SetVector("lens",lens);skin.SetFloat("morph",close);skin.SetMatrix("pose",grip);
        Draw(skin,knifeHand);
        var wrist=grip.MultiplyPoint3x4(new Vector3(.071f,.004f,-.053f));
        var elbow=new Vector3(.338f,-.413f,-.088f);
        var dir=wrist-elbow;
        skin.SetFloat("morph",0);
        skin.SetMatrix("pose",Matrix4x4.TRS(wrist,Quaternion.LookRotation(dir),new Vector3(1,1,dir.magnitude/.4f)));
        Draw(skin,knifeSleeve);
    }
}
