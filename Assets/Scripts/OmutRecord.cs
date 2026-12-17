using UnityEngine;
using Unity.Collections;
using System.IO;
using System.Collections;

// Optional deterministic capture. Use -omutRecord <directory> <lake|mirror|door|eyes|range|cases|second>.
public partial class OmutGame {
    string take;
    int tick;
    bool Recording(string[] args){
        int i=System.Array.IndexOf(args,"-omutRecord");
        if(i<0||i+2>=args.Length||(!enableRange&&(args[i+2]=="range"||args[i+2]=="cases")))return false;
        take=args[i+2];folder=args[i+1];Directory.CreateDirectory(folder);
        checking=true;paused=false;Application.runInBackground=true;AudioListener.pause=false;
        Time.captureFramerate=30;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        StartCoroutine(CaptureFrames());
        return true;
    }
    IEnumerator CaptureFrames(){
        int frames=take switch{"second"=>1110,"cases"=>490,"range"=>1020,"lake"=>480,"mirror"=>330,"door"=>261,_=>720};
        var frameEnd=new WaitForEndOfFrame();
        int channels=(int)AudioSettings.speakerMode;
        Debug.Log($"OMUT RECORD {take} {Screen.width} {Screen.height} {AudioSettings.outputSampleRate} {channels}");
        if(!AudioRenderer.Start()){Debug.LogError("No audio renderer");Application.Quit(1);yield break;}
        var copy=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var pixels=new byte[Screen.width*Screen.height*3];
        using(var rgb=File.Create(Path.Combine(folder,take+".rgb")))
        using(var pcm=File.Create(Path.Combine(folder,take+".pcm"))){
            for(int f=0;f<frames;f++){
                yield return frameEnd;
                int length=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                using(var data=new NativeArray<float>(length,Allocator.Temp)){
                    if(!AudioRenderer.Render(data))Debug.LogError("Audio render failed");
                    var bytes=data.Reinterpret<byte>(4).ToArray();
                    pcm.Write(bytes,0,bytes.Length);
                }
                copy.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                copy.GetRawTextureData<byte>().CopyTo(pixels);
                rgb.Write(pixels,0,pixels.Length);
            }
        }
        AudioRenderer.Stop();Destroy(copy);Time.captureFramerate=0;
        Debug.Log("OMUT RECORD COMPLETE");Application.Quit();
    }
    void RecordStep(){
        float t=tick++/30f;
        if(take=="second"){
            if(tick==1)ResetStory(second:true);
            if(phase==Stage.Woods)Move(1/30f,hasKnife&&timer<1?0:1,0,false);
            if(phase==Stage.Room)Move(1/30f,1,0,false);
            if(tick%30==0)Debug.Log($"Level 2 t={t:F1} {phase} {timer:F2} {pos:F2}");
            return;
        }
        if(take=="cases"){
            if(tick==1||tick==137){
                if(range)EndRange();
                BeginRange(false);
                if(tick==1){
                    pos.z=16;pos.y=Mathf.Max(.83f,1.62f+Ground(pos));
                }
            }
            int f=tick<137?tick:tick-136;
            bool water=tick<137;
            if(f==22)WeaponInput(true,false,false,false,Vector2.zero);
            if(f==49)WeaponInput(false,false,false,true,Vector2.zero);
            yaw=Ease(34,49,f)*(water?1.06f:1.04f);
            pitch=-.16f-Ease(37,53,f)*(water?.46f:.67f);
            if(f==63)Require(water?entryNext==1:cases[0].landed,"Casing impact");
            if(f==106&&!water)Require(cases[0].body.IsSleeping()&&cases[0].gameObject.activeSelf,"Casing at rest");
            if(f==345)Require(!cases[0].gameObject.activeSelf,"Returned casing");
            return;
        }
        if(take=="range"){
            if(tick==1)panel=true;
            if(tick==47)SelectRangeOption(Option(0).center);
            if(tick==79||tick==128||tick==172||tick==335||tick==372||tick==588||tick==657||tick==711||tick==927)
                WeaponInput(true,false,false,false,Vector2.zero);
            if(tick==208||tick==760)WeaponInput(false,true,false,false,Vector2.zero);
            if(tick==408||tick==968)WeaponInput(false,false,true,false,Vector2.zero);
            if(tick==612)panel=true;
            if(tick==641)SelectRangeOption(Option(1).center);
            if(tick==872||tick==901)WeaponInput(false,false,false,true,Vector2.zero);
            if(tick>52&&tick<95)Move(1/30f,1,0,false);
            if(tick>95&&tick<111)Move(1/30f,0,0,false);
            if(tick>104&&tick<=161)pitch=-.103f-.18f*Ease(104,161,tick);
            if(tick>180&&tick<204)pitch=-.283f+.19f*Ease(180,204,tick);
            if(range&&tick%15==0)Debug.Log($"RANGE t={t:F2} {action} {age:F2} ammo={rounds}");
            return;
        }
        if(t==0){
            if(take=="lake")ResetStory();
            else if(take=="eyes")SetStage(Stage.Eyes);
            else{
                SetStage(Stage.Room);
                if(take=="door"){pos.x=2.21f;pos.z=2.51f;pitch=-.2f;}
                else yaw=-Mathf.PI/2;
                RoomStep(0);
            }
        }
        if(take=="lake"&&phase==Stage.Woods){
            if(t>=3&&t<5.4f){yaw=.123f*Mathf.Sin((t-3)*Mathf.PI/1.2f);pitch=-.096f-.12f*Mathf.Sin((t-3)*Mathf.PI/2.4f);}
            Move(1/30f,t<3||t>=5.4f?1:0,0,t>=1.55f&&t<3);
        }else if(take=="mirror"){
            float walk=t<1.88f?1:t>=3.3f&&t<4.02f?-1:t>=5&&t<5.8f?1:
                       t>=6.8f&&t<7.36f?-1:t>=7.36f&&t<8.06f?1:t>=9.3f&&t<10?-1:0;
            Move(1/30f,walk,0,false);
            if(tick%10==0)Debug.Log($"GLASS {t:F2} d={pos.x-MirrorX:F2} up={atGlass} reach={reach:F2}");
        }else if(take=="door"&&tick==25)Interact();

    }
}
