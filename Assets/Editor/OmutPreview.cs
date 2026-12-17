using UnityEditor;
using UnityEditor.SceneManagement;

// Skip straight to any playable scene during development. The entry point
// lives only for the next editor run, and is never serialised into a build.
public static class OmutPreview {
    [MenuItem("Omut/Play from/Shore")]
    static void Shore()=>Launch(1);
    [MenuItem("Omut/Play from/Wake")]
    static void Wake()=>Launch(2);
    [MenuItem("Omut/Play from/Room")]
    static void Room()=>Launch(3);
    [MenuItem("Omut/Play from/Mirror")]
    static void Mirror()=>Launch(4);
    [MenuItem("Omut/Play from/Door")]
    static void Door()=>Launch(5);
    static void Launch(int id){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(OmutBuild.ScenePath);
        SessionState.SetInt("OmutStart",id);
        EditorApplication.EnterPlaymode();
    }
}
