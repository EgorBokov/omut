using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class OmutGame {
    AudioSource fx,wind,air,roar,breath,typing;
    AudioLowPassFilter lungFilter;
    float[] levels;
    float nextGasp,master,airGain=.011f,roarGain=.01f;
    readonly Dictionary<string,List<AudioClip>> sounds=new();
    readonly Dictionary<string,int> variants=new();
    AudioSource Source(string loop=null){
        // Keep the low-pass on the breath only.
        var node=new GameObject(loop??"Effects");
        node.transform.SetParent(transform,false);
        var s=node.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;
        if(loop!=null){s.clip=sounds[loop][0];s.loop=true;s.volume=0;}
        return s;
    }
    void InitSound(){
        using(var reader=new BinaryReader(File.OpenRead(OmutData.PathOf("web.pcm")))){
            while(reader.BaseStream.Position<reader.BaseStream.Length){
                string name=reader.ReadString();
                int rate=reader.ReadInt32();float scale=reader.ReadSingle()/32767;
                int length=reader.ReadInt32();
                var raw=new short[length];
                System.Buffer.BlockCopy(reader.ReadBytes(2*length),0,raw,0,2*length);
                var samples=new float[length];
                for(int i=0;i<length;i++)samples[i]=raw[i]*scale;
                var clip=AudioClip.Create(name,length,1,rate,false);clip.SetData(samples,0);
                if(!sounds.ContainsKey(name)){sounds[name]=new();variants[name]=0;}
                sounds[name].Add(clip);
                if(name=="lungs"){
                    levels=new float[(length+399)/400];
                    float env=0;
                    for(int i=0;i<levels.Length;i++){
                        float power=0;
                        for(int j=i*400;j<Min(length,(i+1)*400);j++)power+=samples[j]*samples[j];
                        float v=Min(1,Sqrt(power/400)*8);
                        levels[i]=env=Lerp(env,v,v>env?.26f:.067f);
                    }
                }
            }
        }
        fx=Source();typing=Source();typing.volume=.94f;
        wind=Source("wind");air=Source("air");roar=Source("roar");breath=Source("lungs");
        lungFilter=breath.gameObject.AddComponent<AudioLowPassFilter>();
        lungFilter.cutoffFrequency=18000;
        wind.Play();air.Play();roar.Play();
    }
    void Cue(string name,float amount=1){
        var clips=sounds[name];
        fx.PlayOneShot(clips[variants[name]++%clips.Count],amount);
    }
    void AudioStage(Stage stage){
        if(stage==Stage.Wake)Cue("breath");
        if(stage==Stage.Hunt)nextGasp=2.69f;
        if(stage==Stage.Black||stage==Stage.Final){
            typing.clip=sounds[stage==Stage.Black?"first":"last"][0];typing.Play();
        }else typing.Stop();
        if(stage==Stage.Eyes){
            promptAt=float.PositiveInfinity;
            lungFilter.cutoffFrequency=18000;breath.volume=0;breath.Play();
        }else breath.Stop();
    }
    static float Follow(float x,float target,float dt,float time)=>Lerp(x,target,1-Exp(-dt/time));
    void Wind(float dt){
        if(phase==Stage.Hunt && timer>=nextGasp){
            float near=Ease(startDist,0,distance);
            Cue("breath",.6f+near*1.32f);nextGasp=timer+Lerp(1.05f,.64f,near);
        }
        bool forest=phase==Stage.Hunt||phase==Stage.Woods;
        bool tail=phase==Stage.Black&&timer<.14f;
        float gain=Indoor?.33f:forest||tail?.42f:0;
        master=Follow(master,gain,dt,Indoor?.39f:forest?.25f:phase==Stage.Final?.082f:.023f);
        if(forest){
            airGain=Follow(airGain,.009f+.062f*Ease(10,-2,Coast(pos)),dt,.34f);
            roarGain=Follow(roarGain,phase==Stage.Hunt?.43f+.88f*Ease(16,0,distance):.03f,dt,.11f);
        }
        // Account for the web compressor's makeup gain and Unity's mono pan law.
        wind.volume=master*1.52f;
        fx.volume=master*1.96f;
        air.volume=master*1.52f*airGain;
        roar.volume=master*1.52f*roarGain;
        if(phase==Stage.Eyes){
            bool hush=timer>=6&&timer<RollEnd;
            breath.volume=Follow(breath.volume,(hush?.42f:.8f)*.94f,dt,timer<6?.065f:.7f);
            lungFilter.cutoffFrequency=Follow(lungFilter.cutoffFrequency,hush?1500:18000,dt,.7f);
        }
    }
}
