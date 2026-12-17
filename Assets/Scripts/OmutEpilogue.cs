using UnityEngine;
using static UnityEngine.Mathf;
public partial class OmutGame {
    Material epilogue;
    Texture2D roll;
    RenderTexture watch,horizontal,composite;
    float promptAt=float.PositiveInfinity;
    float RollWidth=>Min(1,1.85f*Screen.height/Max(1,Screen.width));
    float RollHeight=>roll.height*RollWidth*Screen.width/(roll.width*Max(1f,Screen.height));
    float RollEnd=>6+(.845f+RollHeight)/.066f;
    void UpdateEpilogue(){
        if(timer<6)return;
        if(float.IsPositiveInfinity(promptAt)){
            if(timer>=RollEnd||(checking?take!=null&&tick==319:Input.anyKeyDown))promptAt=timer;
            return;
        }
        if(checking)return;
        bool click=Input.GetMouseButtonDown(0)&&Abs(Input.mousePosition.x-Screen.width*.5f)<180&&Abs(Input.mousePosition.y-Screen.height*.111f)<26;
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||click)ResetStory();
    }
    void DrawEpilogue(){
        int w=Max(1,Screen.width),h=Max(1,Screen.height);
        if(!watch||watch.width!=w||watch.height!=h){
            Release(watch);Release(horizontal);Release(composite);
            watch=Target(w,h,0);horizontal=Target(w,h,0);composite=Target(w,h,0);
        }
        var previous=RenderTexture.active;
        var m=epilogue;
        float rows=Clamp(Round(h*.5f),320,590);
        m.SetVector("res",new Vector4(Round(rows*w/h),rows));
        m.SetVector("outputSize",new Vector4(w,h));
        m.SetFloat("time",timer);
        m.SetFloat("air",levels[FloorToInt(Repeat(timer,11.54f)*60)%levels.Length]);
        m.SetFloat("dim",Ease(6,8.6f,timer)*(1-Ease(RollEnd,RollEnd+2.6f,timer)));
        m.SetFloat("rollTop",.845f+(6-timer)*.066f);
        m.SetFloat("rollHeight",RollHeight);m.SetFloat("rollWidth",RollWidth);
        m.SetFloat("limit",Min(.845f,.889f-25f/h));
        m.SetTexture("credits",roll);
        void Pass(int mode,Texture input,RenderTexture output){
            Graphics.SetRenderTarget(output);
            m.SetTexture("src",input);m.SetFloat("mode",mode);Draw(m,quad);
        }
        Pass(0,Texture2D.blackTexture,watch);
        Pass(1,watch,horizontal);
        Pass(2,horizontal,composite);
        Graphics.SetRenderTarget(previous);
    }
}
