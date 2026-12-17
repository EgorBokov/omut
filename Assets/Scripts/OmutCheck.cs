using UnityEngine;
using System.IO;
using System.Collections;

// Optional local smoke run for standalone players. No hooks are active in normal play.
public partial class OmutGame {
    bool checking,introShot;
    string folder;
    int checkIndex;
    void ReadCheck(){
        var args=System.Environment.GetCommandLineArgs();
        if(Recording(args))return;
        for(int i=1;i<args.Length-1;i++)if(args[i]=="-omutCheck"){
            folder=args[i+1];Directory.CreateDirectory(folder);checking=true;paused=false;Application.runInBackground=true;AudioListener.pause=false;AudioListener.volume=0;
        }
    }
    IEnumerator SaveShot(string name){
        yield return new WaitForEndOfFrame();
        var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
        image.Apply();File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());Destroy(image);
    }
    void Shot(string name){StartCoroutine(SaveShot(name));}
    void Require(bool ok,string message){
        if(!ok){Debug.LogError("Range check failed "+message);Application.Quit(1);}
    }
    void CheckStep(){
        switch(checkIndex){
            case 0:if(phase==Stage.Intro&&timer>1.3f&&!introShot){Shot("Intro");introShot=true;}if(phase==Stage.Menu&&timer>.2f){Shot("Menu");checkIndex++;}break;
            case 1:SetStage(Stage.Woods);checkIndex++;break;
            case 2:
                if(phase==Stage.Woods){
                    if(travel==0 && pos.z>10 && pos.z<10.15f)Shot("Lake");
                    Move(1/30f,1,0,true);
                }else checkIndex++;
                break;
            case 3:if(phase==Stage.Hunt&&distance<3.3f){Shot("Chase");checkIndex++;}break;
            case 4:if(phase==Stage.Black&&timer>7){Shot("Text");checkIndex++;}break;
            case 5:if(phase==Stage.Black)timer=15;else if(phase==Stage.Wake&&timer>2.4f){Shot("Wake");checkIndex++;}break;
            case 6:if(phase==Stage.Room){yaw=-Mathf.PI/2;checkIndex++;}break;
            case 7:Move(1/30f,1,0,false);if(pos.x< -2.52f&&reach>.99f&&gestureTime>.5f){Shot("Mirror");checkIndex++;}break;
            case 8:Move(1/30f,-1,0,false);if(pos.x>-.11f){yaw=0;checkIndex++;}break;
            case 9:Move(1/30f,1,0,false);if(pos.z>.34f&&target==1){Shot("Table");checkIndex++;}break;
            case 10:Interact();checkIndex++;break;
            case 11:if(timer>3.76f){Shot("Tape");checkIndex++;}break;
            case 12:if(timer>8.6f){Shot("Deck");checkIndex++;}break;
            case 13:
                if(phase==Stage.Woods){
                    Require(secondVisit&&!hasKnife,"Tape switches chapters");
                    checkIndex=40;
                }
                break;
            case 40:
                if(phase==Stage.Woods)Move(1/30f,1,0,true);
                if(phase==Stage.Discovery)checkIndex++;
                break;
            case 41:
                if(timer>1.92f){Shot("Shore");checkIndex++;}
                break;
            case 42:
                if(timer>5.28f){Shot("Knife");checkIndex++;}
                break;
            case 43:
                if(timer>10){
                    Require(phase==Stage.Discovery&&!Control&&Mathf.Abs(Wrap(yaw-emptyYaw))<.01f,"Empty forest");
                    Shot("EmptyForest");checkIndex++;
                }
                break;
            case 44:
                if(phase==Stage.Woods){
                    Require(hasKnife&&Control&&Mathf.Abs(Wrap(yaw-shoreYaw))<.01f,"Return to lake");
                    Shot("SecondLake");checkIndex++;
                }
                break;
            case 45:
                if(phase==Stage.Woods)Move(1/30f,1,0,false);
                if(phase==Stage.Hunt){
                    Require(Coast(pos)<0,"Second ambush only in water");
                    checkIndex++;
                }
                break;
            case 46:
                if(phase==Stage.Hunt&&distance<4){Shot("SecondChase");checkIndex++;}
                break;
            case 47:
                if(phase==Stage.Wake&&timer>2){Shot("SecondWake");checkIndex++;}
                break;
            case 48:
                if(phase==Stage.Room){
                    Move(1/30f,1,0,false);
                    RoomStep(0);
                    if(pos.z>.34f){
                        Require(secondVisit&&target==0,"No second tape prompt");
                        Interact();Require(phase==Stage.Room,"Tape locked");
                        Shot("TableAfter");checkIndex=14;
                    }
                }
                break;
            case 14:Move(1/30f,0,1,false);if(pos.x>2.22f)checkIndex++;break;
            case 15:Move(1/30f,1,0,false);if(pos.z>2.58f&&target==2){Interact();checkIndex++;}break;
            case 16:if(timer>1.91f){Shot("Door");checkIndex++;}break;
            case 17:if(phase==Stage.Final){timer=16;checkIndex++;}break;
            case 18:Shot("Final");checkIndex++;break;
            case 19:if(phase==Stage.Final)timer=24;else if(phase==Stage.Eyes&&timer>3){Shot("Eyes");checkIndex++;}break;
            case 20:
                if(!float.IsPositiveInfinity(promptAt))Debug.LogError("Restart prompt too early");
                timer=17;Shot("Credits");checkIndex++;break;
            case 21:
                if(!float.IsPositiveInfinity(promptAt))Debug.LogError("Restart prompt appeared without input");
                timer=RollEnd+.1f;checkIndex++;break;
            case 22:
                if(float.IsPositiveInfinity(promptAt))Debug.LogError("Restart prompt missing");
                timer+=3;Shot("Restart");checkIndex++;break;
            case 23:
                ResetStory(true);
                Require(!secondVisit&&!hasKnife,"New game resets chapters");
                if(!enableRange){checkIndex=36;break;}
                TogglePanel();Shot("RangePanel");checkIndex++;break;
            case 24:
                SelectRangeOption(Option(0).center);
                Require(range&&Armed&&phase==Stage.Woods&&rounds==5,"Lake button");
                checkIndex++;break;
            case 25:
                if(action==Action.Ready){Shot("Shotgun");checkIndex++;}break;
            case 26:
                if(action!=Action.Ready)break;
                if(rounds>0)WeaponInput(true,false,false,false,Vector2.zero);
                else{
                    WeaponInput(true,false,false,false,Vector2.zero);
                    Require(rounds==0&&emptyClick>0,"Dry fire");
                    WeaponInput(false,false,true,false,Vector2.zero);checkIndex++;
                }
                break;
            case 27:
                if(action==Action.Chamber){Require(rounds==5,"Magazine full");checkIndex++;}break;
            case 28:
                if(action==Action.Ready){WeaponInput(false,true,false,false,Vector2.zero);checkIndex++;}break;
            case 29:
                if(action==Action.Inspect&&age>.98f){Shot("Inspection");checkIndex++;}break;
            case 30:
                Move(1/30f,1,0,true);
                if(travel>3.5f){
                    Require(phase==Stage.Woods,"Disabled chase");
                    TogglePanel();SelectRangeOption(Option(1).center);
                    Require(phase==Stage.Room&&rounds==5,"Room button");checkIndex++;
                }
                break;
            case 31:
                if(action==Action.Ready){WeaponInput(true,false,false,false,Vector2.zero);checkIndex++;}break;
            case 32:
                if(action==Action.Ready){
                    Require(rounds==4,"Room fire");WeaponInput(false,false,false,true,Vector2.zero);checkIndex++;
                }
                break;
            case 33:
                if(!armed){
                    Require(target==0,"Disabled plot");TogglePanel();SelectRangeOption(Option(2).center);
                    Require(Armed&&rounds==5,"Refill");checkIndex++;
                }
                break;
            case 34:
                if(action==Action.Ready){
                    yaw=-Mathf.PI*.5f;pitch=-.05f;pos.x=-1.87f;pos.z=-.22f;
                    Shot("RangeMirror");checkIndex++;
                }
                break;
            case 35:
                TogglePanel();SelectRangeOption(Option(3).center);
                Require(!range&&!panel&&phase==Stage.Menu,"Return to menu");
                Debug.Log("OMUT RANGE CHECK COMPLETE");checkIndex++;break;
            case 36:Debug.Log("OMUT CHECK COMPLETE");Application.Quit();checkIndex++;break;
        }
        if(Time.realtimeSinceStartup>120){Debug.LogError("Check timeout "+checkIndex);Application.Quit(1);}
    }
}
