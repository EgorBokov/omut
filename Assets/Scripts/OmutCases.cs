using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public partial class OmutGame {
    const float CaseDt=1f/120f;
    const float CaseLife=10;
    readonly OmutCasing[] cases=new OmutCasing[16];
    Scene caseScene;
    PhysicsScene casePhysics;
    MeshCollider exterior,interior;
    PhysicsMaterial brass;
    Material spent;
    int caseNext,entryNext;
    float caseTime;

    GameObject PhysicsObject(string label){
        var go=new GameObject(label);
        SceneManager.MoveGameObjectToScene(go,caseScene);
        return go;
    }
    MeshCollider Scenery(string id){
        using var f=new BinaryReader(new GZipStream(File.OpenRead(OmutData.PathOf("Range/"+id+".gz")),CompressionMode.Decompress));
        var vertices=new Vector3[f.ReadInt32()];
        var indices=new int[f.ReadInt32()];
        for(int i=0;i<vertices.Length;i++)vertices[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
        for(int i=0;i<indices.Length;i++)indices[i]=f.ReadInt32();
        var mesh=new Mesh{name=id,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=vertices,triangles=indices};
        var shape=PhysicsObject(id).AddComponent<MeshCollider>();
        shape.contactOffset=.001f;
        shape.sharedMesh=mesh;
        mesh.UploadMeshData(true);
        return shape;
    }
    void InitCases(bool inside){
        if(!caseScene.IsValid()){
            // A local scene can pause with the range panel and advance by
            // exactly the same substeps during capture and normal play.
            caseScene=SceneManager.CreateScene("Brass",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            casePhysics=caseScene.GetPhysicsScene();
            brass=new PhysicsMaterial("Shell"){bounciness=.39f,dynamicFriction=.52f,staticFriction=.61f,
                bounceCombine=PhysicsMaterialCombine.Maximum};
            for(int i=0;i<cases.Length;i++){
                var go=PhysicsObject("Casing "+i);
                go.SetActive(false);
                var shape=go.AddComponent<CapsuleCollider>();
                shape.direction=2;shape.radius=.0097f;shape.height=.056f;
                shape.contactOffset=.001f;shape.sharedMaterial=brass;
                var c=cases[i]=go.AddComponent<OmutCasing>();
                var rb=c.body=go.AddComponent<Rigidbody>();
                rb.mass=.009f;rb.maxAngularVelocity=44;rb.angularDamping=.86f;
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            }
        }
        ClearCases();
        brass.bounciness=inside?.36f:.17f;
        if(inside&&!interior)interior=Scenery("interior");
        if(!inside&&!exterior)exterior=Scenery("exterior");
        if(interior)interior.enabled=inside;
        if(exterior)exterior.enabled=!inside;
    }
    void ClearCases(){
        foreach(var c in cases)if(c)c.gameObject.SetActive(false);
        caseNext=entryNext=0;caseTime=0;
    }
    void DisposeCases(){
        if(!caseScene.IsValid())return;
        if(exterior)Destroy(exterior.sharedMesh);
        if(interior)Destroy(interior.sharedMesh);
        Destroy(brass);Destroy(spent);
        if(caseScene.isLoaded)SceneManager.UnloadSceneAsync(caseScene);
    }
    void EjectCase(Quaternion view){
        int index=caseNext++%cases.Length;
        var c=cases[index];
        var rb=c.body;
        c.age=0;c.landed=c.contact=c.supported=false;
        var origin=pos+view*GunPoint(new Vector3(.028f,.037f,-.044f));
        // Keep the ejection port on the player's side of a nearby wall.
        Vector3 delta=origin-pos;
        if(casePhysics.SphereCast(pos,.03f,delta.normalized,out var wall,delta.magnitude))
            origin=pos+delta.normalized*Max(0,wall.distance-.005f);
        c.transform.SetPositionAndRotation(origin,view*Quaternion.Euler(0,0,48));
        c.gameObject.SetActive(true);
        rb.position=origin;rb.rotation=c.transform.rotation;
        rb.linearVelocity=view*new Vector3(1.46f+.11f*Sin(index*5),1.58f,.33f+.19f*Sin(index*3.7f));
        rb.angularVelocity=view*new Vector3(17,8,4+index%4);
        rb.WakeUp();
    }
    void StepCases(float dt){
        caseTime+=dt;
        while(caseTime>=CaseDt){
            caseTime-=CaseDt;
            bool moving=false;
            foreach(var c in cases){
                if(!c.gameObject.activeSelf)continue;
                c.age+=CaseDt;
                if(c.age>=CaseLife){c.gameObject.SetActive(false);continue;}
                if(!c.body.IsSleeping())moving=true;
            }
            if(!moving)continue;
            casePhysics.Simulate(CaseDt);
            foreach(var c in cases){
                if(!c.gameObject.activeSelf)continue;
                var p=c.body.position;
                if(!Indoor&&p.y<=.009f&&Coast(p)<0){
                    entryNext++;Ring(p);
                    c.gameObject.SetActive(false);
                    if(checking)Debug.Log($"OMUT CASE water {p:F3}");
                }else if(c.contact&&!c.landed){
                    c.landed=true;Sound("case",Indoor?1:.54f);
                    if(checking)Debug.Log($"OMUT CASE impact {p:F3}");
                }
                // Rolling resistance on dirt and wood acts only during
                // sustained support, never during the free-flight arc.
                if(c.supported&&!c.body.IsSleeping()){
                    c.supported=false;
                    float drag=Indoor?.94f:.82f;
                    c.body.linearVelocity*=drag;
                    c.body.angularVelocity*=drag;
                    if(c.body.linearVelocity.sqrMagnitude<.012f&&c.body.angularVelocity.sqrMagnitude<64){
                        c.body.linearVelocity=c.body.angularVelocity=Vector3.zero;
                        c.body.Sleep();
                    }
                }
            }
        }
    }
    void DrawCases(float sign){
        if(!range)return;
        // Match the world depth projection before the weapon clears depth.
        var view=Matrix4x4.identity;
        view.SetRow(0,new Vector4(angles.y,0,-angles.x,0));
        view.SetRow(1,new Vector4(-angles.x*angles.z,angles.w,-angles.y*angles.z,0));
        view.SetRow(2,new Vector4(angles.x*angles.w,angles.z,angles.y*angles.w,0));
        var flip=Indoor?Matrix4x4.Translate(new Vector3(MirrorX*(1-sign),0,0))*Matrix4x4.Scale(new Vector3(sign,1,1))
                       :Matrix4x4.Scale(new Vector3(1,sign,1));
        view=view*Matrix4x4.Translate(-eye)*flip;
        spent.SetVector("lens",new Vector4(zoom/aspect,zoom));
        spent.SetFloat("casePlane",Indoor?.0245f:.075f);
        spent.SetFloat("roomTone",1);
        foreach(var c in cases){
            if(!c.gameObject.activeSelf)continue;
            spent.SetMatrix("pose",view*TR(c.body.position,c.body.rotation));
            spent.SetFloat("caseFade",Ease(CaseLife-1.6f,CaseLife,c.age));
            Draw(spent,shellModel);
        }
    }
}
