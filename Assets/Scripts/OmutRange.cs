using UnityEngine;
using static UnityEngine.Mathf;

// Test mode shares movement and scenery with the story but has no cutscene triggers.
public partial class OmutGame {
    [Tooltip("Show the sandbox menu and enable Tab/F1 shortcuts in test builds.")]
    public bool enableRange=true;
    bool range,panel,armed;
    bool Armed=>range&&armed;
    const int Capacity=5;
    int rounds;
    enum Action { Ready, Inspect, Shot, Loading, Chamber, Equip, Stow }
    Action action;
    float age,kick,gunClock,smokeAge=9,emptyClick,spread;
    bool needsChamber,interrupt,repeatLoad;
    Vector2 sway;
    Vector3 smokeStart,smokeDrift,impact;
    bool strikeWater;
    AudioSource weaponAudio;
    void BeginRange(bool indoors){
        if(!gun)InitWeapon();
        InitCases(indoors);
        bool first=!range;
        panel=false;range=true;
        if(first){rounds=Capacity;armed=true;}
        ResetStory();
        if(indoors){
            SetStage(Stage.Room);pos.x=1.54f;pos.z=-.42f;
            yaw=-.61f;pitch=-.11f;autoLook=false;RoomStep(0);
        }else{pos=new Vector3(0,0,9.3f);pos.y=Ground(pos)+1.62f;pitch=-.103f;}
        weaponAudio.Stop();
        ResetWeapon();
        if(armed)Animate(Action.Equip);
        Debug.Log("OMUT RANGE "+(indoors?"Room":"Lake"));
    }
    void ResetWeapon(){
        action=Action.Ready;age=kick=spread=emptyClick=0;
        smokeAge=10;needsChamber=interrupt=repeatLoad=false;sway=Vector2.zero;
    }
    void EndRange(){
        range=panel=armed=false;ResetWeapon();ClearCases();
        if(weaponAudio)weaponAudio.Stop();
        ResetStory(true);
    }
    void TogglePanel(){
        panel=!panel;velocity=Vector3.zero;
        Capture(!panel&&Control);
    }
    bool RangeInput(){
        if(!enableRange||checking)return false;
        if(phase!=Stage.Menu&&!Control)return false;
        bool click=Input.GetMouseButtonDown(0);
        if(Input.GetKeyDown(KeyCode.F1)||Input.GetKeyDown(KeyCode.Tab)||
            ((range||panel)&&Input.GetKeyDown(KeyCode.Escape))){
            TogglePanel();return true;
        }
        if(!panel){
            if(phase==Stage.Menu&&click&&Badge.Contains(Pointer)){TogglePanel();return true;}
            return false;
        }
        if(click)SelectRangeOption(Pointer);
        return true;
    }
    void SelectRangeOption(Vector2 pointer){
        if(!panel||!enableRange)return;
        int button=-1;
        for(int i=0;i<5;i++)if(Option(i).Contains(pointer))button=i;
        switch(button){
            case 0:case 1:BeginRange(button==1);break;
            case 2:if(range){rounds=Capacity;ResetWeapon();armed=true;Animate(Action.Equip);TogglePanel();}break;
            case 3:EndRange();break;
            case 4:TogglePanel();break;
        }
    }
    void Animate(Action state){
        action=state;age=0;
        if(state==Action.Inspect||state==Action.Equip||state==Action.Loading||state==Action.Stow)Sound("cloth");
    }
    void Sound(string id,float volume=1)=>weaponAudio.PlayOneShot(sounds[id][0],volume);
    void WeaponInput(bool shoot,bool inspect,bool reload,bool swap,Vector2 look){
        sway=Vector2.ClampMagnitude(sway+look*.33f,.027f);
        if(action==Action.Loading){
            if((shoot||swap)&&age<.73f)interrupt=true;
            return;
        }
        if(action!=Action.Ready)return;
        if(swap){
            if(armed)Animate(Action.Stow);
            else{armed=true;Animate(Action.Equip);}
        }else if(armed){
            if(shoot){
                if(rounds>0)Shoot();
                else if(emptyClick<=0){Sound("dry");emptyClick=.26f;}
            }else if(reload&&rounds<Capacity){
                needsChamber=rounds==0;interrupt=repeatLoad=false;Animate(Action.Loading);
            }else if(inspect)Animate(Action.Inspect);
        }
    }
    void Shoot(){
        rounds--;Animate(Action.Shot);Sound(Indoor?"inside":"outside");
        smokeAge=0;
        var view=Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0);
        smokeStart=pos+view*GunPoint(new Vector3(0,.032f,.501f));
        smokeDrift=view*new Vector3(-.052f,.13f,.19f);
        var dir=view*Vector3.forward;
        impact=pos+dir*25;strikeWater=false;
        for(float t=.3f;t<75;t+=.065f){
            Vector3 p=pos+dir*t;
            if(Indoor){
                if(p.y<.03f||p.y>2.9f||p.z>3.37f||p.z< -1.93f||Abs(p.x)>3.15f){impact=p-dir*.08f;break;}
            }else if(p.y<=Max(0,Ground(p))){
                strikeWater=Coast(p)<0;impact=p;
                break;
            }
        }

        if(!Indoor)foreach(var o in obstacles){
            float along=Vector3.Dot(new Vector3(o.x-pos.x,0,o.z-pos.z),Forward(yaw))/Max(.05f,Cos(pitch));
            if(along<.2f||along>=(impact-pos).magnitude)continue;
            var p=pos+dir*along;
            if(p.y<Ground(p)+5&&new Vector2(p.x-o.x,p.z-o.z).sqrMagnitude<o.y*o.y){impact=p-dir*o.y;strikeWater=false;}
        }
        if(strikeWater)Ring(impact);
    }
    void WeaponStep(float dt){
        if(!range)return;
        gunClock+=dt;sway*=Exp(-dt*9);emptyClick-=dt;
        float old=age;age+=dt;smokeAge+=dt;
        StepCases(dt);
        kick=Ease(0,.065f,smokeAge)*Exp(-Max(0,smokeAge-.065f)*8);
        spread=Ease(0,.04f,smokeAge)*Exp(-Max(0,smokeAge-.04f)*4.5f);
        bool At(float t)=>old<t&&age>=t;
        switch(action){
            case Action.Shot:case Action.Chamber:
                bool fired=action==Action.Shot;
                if(At(.26f))Sound("back");
                if(fired&&At(.389f)){
                    var view=Quaternion.Euler(-pitch*Rad2Deg,yaw*Rad2Deg,0);
                    EjectCase(view);
                }
                if(At(.52f))Sound("close");
                if(age>.85f)Animate(Action.Ready);
                break;
            case Action.Loading:
                if(At(.51f))Sound("load");
                if(At(.623f))rounds=Min(Capacity,rounds+1);
                if(age>=1.035f){
                    if(rounds<Capacity&&!interrupt){repeatLoad=true;Animate(Action.Loading);}
                    else Animate(needsChamber?Action.Chamber:Action.Ready);
                }
                break;
            case Action.Inspect:
                if(At(1.94f))Sound("cloth");
                if(age>=3.55f)Animate(Action.Ready);
                break;
            case Action.Equip:case Action.Stow:
                if(age>.46f){armed=action==Action.Equip;Animate(Action.Ready);}
                break;
        }
    }
    float ScaleUI=>Min(1.36f,Screen.width/560f,Screen.height/490f);
    Vector2 Pointer=>new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
    Rect Badge=>new Rect(Screen.width-171,17,152,34);
    Rect PanelRect(float x,float y,float w,float h){
        float s=ScaleUI;
        return new Rect(Screen.width*.5f+x*s,Screen.height*.5f+y*s,w*s,h*s);
    }
    Rect Option(int i)=>i<2?PanelRect(i==0?-211:5,-100,206,62):
        i==2?PanelRect(-211,-29,422,34):PanelRect(i==3?-211:5,132,206,38);
    static readonly Color scarlet=new(.87f,.11f,.068f),ash=new(.68f,.68f,.65f);
    void Tint(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void RangeGUI(){
        if(!enableRange)return;
        if(!panel){
            if(phase==Stage.Menu){
                Tint(Badge,Badge.Contains(Pointer)?scarlet:Color.black);
                Label("TAB    /    ПОЛИГОН",Badge,13,Color.white);
            }else if(Armed&&(action==Action.Ready||action==Action.Shot)){
                float diameter=(15+spread*22)*Clamp(Screen.height/850f,.86f,2);
                GUI.DrawTexture(new Rect((Screen.width-diameter)/2,(Screen.height-diameter)/2,diameter,diameter),reticle);
            }
            return;
        }
        float scale=ScaleUI;
        Tint(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.68f));
        Tint(PanelRect(-238,-193,476,391),new Color(.052f,.052f,.052f));
        Tint(PanelRect(-238,-193,476,3),scarlet);
        Label("П О Л И Г О Н",PanelRect(-211,-178,422,43),(int)(25*scale),Color.white);
        Label($"ОМУТ    /    ТЕСТОВЫЙ РЕЖИМ    /    {Application.version}",PanelRect(-211,-136,422,23),(int)(11*scale),ash);
        string[] labels={"ОЗЕРО","КОМНАТА","Пополнить дробовик","Главное меню","Закрыть    Tab"};
        for(int i=0;i<5;i++){
            if(!range&&i==2)continue;
            var r=Option(i);
            bool selected=range&&(i==(Indoor?1:0));
            Tint(r,r.Contains(Pointer)?scarlet:selected?new Color(.38f,.072f,.05f):new Color(.135f,.135f,.14f));
            Label(labels[i],r,(int)(scale*(i<2?17:14)),Color.white);
        }
        if(!range)Label("Выбери локацию для свободной игры",Option(2),(int)(scale*14),ash);
        Label("ЛКМ    Выстрел       R    Зарядить       F    Осмотр",PanelRect(-222,16,444,28),(int)(14*scale),Color.white);
        Label("Q    Убрать / достать       Tab    Сменить локацию",PanelRect(-222,44,444,28),(int)(14*scale),Color.white);
        Label("Красные патроны на боку показывают остаток",PanelRect(-222,80,444,26),(int)(13*scale),ash);
    }
}
