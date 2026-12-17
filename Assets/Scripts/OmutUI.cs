using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class OmutGame {
    const string First="В 1984 году меня ужалил скорпион. Я до сих пор это чувствую";
    const string Last="В 1984 я был убит на гавани Сэнт-Невис. Имя моего убийцы Маркус Робертс. "+First;
    Dictionary<char,int[]> glyphs=new();
    string caption;
    float[] times;
    int typed;

    GUIStyle textStyle;
    Font interfaceFont;
    void InitUI(){
        interfaceFont=Resources.Load<Font>("LiberationSans-Regular");
        foreach(string line in File.ReadAllLines(OmutData.PathOf("glyphs.bin"))){
            if(line.Length>2)glyphs[line[0]]=System.Array.ConvertAll(line.Substring(2).Split(','),int.Parse);
        }
        epilogue=ShaderMat("Epilogue");roll=OmutData.Image("roll.png");
    }
    void StartText(bool final){
        caption=final?Last:First;times=new float[caption.Length];typed=0;
        float t=1.04f;
        for(int i=0;i<caption.Length;i++){
            if(i>0){
                char c=caption[i-1];t+=c=='.'?.43f:c==' '?.107f:c=='-'?.138f:.065f+((caption[i]*13+i*29)%43)*.001f;
            }
            times[i]=t;
        }
    }
    void TypeStep(){
        if(phase==Stage.Black&&secondVisit){
            if(timer>=1.15f){SetStage(Stage.Wake);Cutscene(0);}
            return;
        }
        while(typed<times.Length&&timer>=times[typed])typed++;
        if(timer>=times[times.Length-1]+6.95f){
            if(phase==Stage.Black){SetStage(Stage.Wake);Cutscene(0);}else SetStage(Stage.Eyes);
        }
    }
    void CaptionGUI(int w,int h){
        var lines=new List<string>();string row="";
        int limit=w<h?21:w<h*1.2f?32:44;
        foreach(string word in caption.Split(' ')){
            if(row.Length>0&&(row.Length+word.Length+1>limit||row.EndsWith("."))){lines.Add(row);row="";}
            row+=(row.Length>0?" ":"")+word;
        }
        lines.Add(row);int cols=0;foreach(string line in lines)cols=Max(cols,line.Length);
        int px=Max(1,Min(7,FloorToInt(w*.90f/(cols*6)),h/(lines.Count*16)));
        int off=0;
        float elapsed=timer-times[times.Length-1];
        GUI.color=new Color(.94f,.94f,.91f,1-Ease(6,6.7f,elapsed));
        for(int l=0;l<lines.Count;l++){
            string line=lines[l];int start=(w-(line.Length*6-1)*px)/2,y=h/2+((2*l-lines.Count+1)*7-4)*px;
            int n=typed-off;
            for(int i=0;i<Min(n,line.Length);i++){
                if(!glyphs.TryGetValue(line[i],out var bits))continue;
                for(int j=0;j<bits.Length;j++)for(int k=0;k<5;k++)if((bits[j]&(16>>k))!=0)
                    GUI.DrawTexture(new Rect(start+px*(6*i+k),y+j*px,px,px),Texture2D.whiteTexture);
            }
            if(n>=0&&n<=line.Length&&elapsed<.55f&&typed>0)
                GUI.DrawTexture(new Rect(start+n*6*px,y,px,px*8),Texture2D.whiteTexture);
            off+=line.Length+1;
        }
    }
    void Label(string str,Rect r,int size,Color color){
        if(textStyle==null)textStyle=new GUIStyle{alignment=TextAnchor.MiddleCenter,font=interfaceFont};
        textStyle.fontSize=size;textStyle.normal.textColor=color;GUI.Label(r,str,textStyle);
    }
    void Keycap(string label,float x,float y,float w,float h){
        Rect r=new Rect(x-w/2,y-h/2,w,h);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Color.white,0,7);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Color.black,2,7);
        Label(label,r,(int)(h*.58f),Color.black);
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        int w=Screen.width,h=Screen.height,size=Clamp(h/42,14,30);Rect full=new Rect(0,0,w,h);
        GUI.color=Color.white;
        if(phase==Stage.Intro){
            if(movie&&movie.texture)GUI.DrawTexture(full,movie.texture,ScaleMode.ScaleToFit,false);
        }else if(Drawing){
            if(screen)GUI.DrawTexture(full,screen,ScaleMode.StretchToFill,false);
            if(phase==Stage.Menu){
                float scale=Max(1,Min(w/530f,h/300f));
                GUI.DrawTexture(new Rect(w*.047f,h*.80f,82*scale,23*scale),logo);
                GUI.color=new Color(0,0,0,.68f);
                GUI.DrawTexture(new Rect(0,h*.90f,w,h*.065f),Texture2D.whiteTexture);
                GUI.color=Color.white;
                Label("WASD   ИДТИ      МЫШЬ   ОБЗОР      SHIFT   БЕГ      M   ЗВУК      F   ЭКРАН",new Rect(0,h*.9f,w,h*.065f),Min(size,w/42),Color.white);
            }else if(target!=0)Keycap("E",hint.x,hint.y,size*1.9f,size*1.9f);
        }else if(phase==Stage.Eyes){
            if(composite)GUI.DrawTexture(full,composite,ScaleMode.StretchToFill,false);
            if(timer>=promptAt){
                GUI.color=new Color(1,1,1,Ease(0,.83f,timer-promptAt));
                float y=h*.889f;
                Keycap("Enter",w*.5f-size*5.7f,y,size*4,size*1.95f);
                Label(", чтобы начать сначала",new Rect(w*.5f-size*3.86f,y-size,size*12,size*2),size,Color.white);
            }
        }else if(phase==Stage.Black&&secondVisit)GUI.DrawTexture(full,Texture2D.blackTexture);
        else if(times!=null)CaptionGUI(w,h);
        GUI.color=Color.white;
        RangeGUI();
    }
}
