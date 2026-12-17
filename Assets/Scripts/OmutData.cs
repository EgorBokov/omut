using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Mesh streams are shared by both players. TEXCOORD0 stores tint + 3 surface parameters,
// NORMAL carries the source UV and material id. The butcher has its own layout.
public static class OmutData {
    public static string PathOf(string name)=>Path.Combine(Application.streamingAssetsPath,name);
    public static byte[] Read(string name)=>File.ReadAllBytes(PathOf(name));
    public static Texture2D Image(string name,bool mip=true){
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,mip);
        if(!tex.LoadImage(Read(name),true))throw new IOException(name);
        tex.name=name;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=mip?FilterMode.Trilinear:FilterMode.Point;
        return tex;
    }
    static VertexAttributeDescriptor[] layout={
        new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
        new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4)
    };
    public static void Upload(Mesh m,float[] data,int[] indices=null){
        int count=data.Length/10;
        if(indices!=null||m.vertexCount!=count){
            m.Clear(false);
            if(count==0)return;
            m.indexFormat=IndexFormat.UInt32;
            m.SetVertexBufferParams(count,layout);
            if(indices==null){indices=new int[count];for(int i=0;i<count;i++)indices[i]=i;}
            m.SetIndices(indices,MeshTopology.Triangles,0,false);
        }
        if(count>0)m.SetVertexBufferData(data,0,0,data.Length,0,MeshUpdateFlags.DontRecalculateBounds);
    }
    public static Mesh Surface(string name,byte[] buf=null){
        if(buf==null)buf=Read(name+".bin");
        var f=new float[buf.Length/4];Buffer.BlockCopy(buf,0,f,0,buf.Length);
        var m=new Mesh{name=name};Upload(m,f);m.RecalculateBounds();m.UploadMeshData(true);return m;
    }
    public static Mesh[] Forest(){
        var list=new List<Mesh>();
        using(var reader=new BinaryReader(new GZipStream(File.OpenRead(PathOf("forest.gz")),CompressionMode.Decompress))){
            while(true){
                int bytes;
                try{bytes=reader.ReadInt32();}catch(EndOfStreamException){break;}
                list.Add(Surface("Grove "+list.Count,reader.ReadBytes(bytes)));
            }
        }
        return list.ToArray();
    }
    public static Mesh Actor(){
        using(var f=new BinaryReader(File.OpenRead(PathOf("butcher.bin")))){
            int count=f.ReadInt32(),part=f.ReadInt32();
            var pos=new Vector3[count];var normal=new Vector3[count];var st=new Vector4[count];var ao=new Vector2[count];
            for(int i=0;i<count;i++){
                pos[i]=new Vector3(f.ReadInt16(),f.ReadInt16(),f.ReadInt16());
                normal[i]=new Vector3(f.ReadSByte(),f.ReadSByte(),f.ReadSByte())/127f;
                ao[i].x=f.ReadByte()/255f;
                st[i]=new Vector4(f.ReadUInt16()/65535f,f.ReadUInt16()/65535f,f.ReadByte(),f.ReadByte());
            }
            var m=new Mesh{name="Butcher",indexFormat=IndexFormat.UInt32};
            m.vertices=pos;m.normals=normal;m.SetUVs(0,st);m.uv2=ao;
            var bytes=f.ReadBytes((int)(f.BaseStream.Length-f.BaseStream.Position));var ix=new int[bytes.Length/4];
            Buffer.BlockCopy(bytes,0,ix,0,bytes.Length);
            m.subMeshCount=2;
            m.SetIndices(ix,0,part,MeshTopology.Triangles,0,false);
            m.SetIndices(ix,part,ix.Length-part,MeshTopology.Triangles,1,false);
            m.bounds=new Bounds(Vector3.zero,Vector3.one*6);m.UploadMeshData(true);return m;
        }
    }
}

// Quantised vertex cache. Topology changes at pickup, release and occlusion cuts.
// Sampling interpolates positions and normals only within a single topology.
public sealed class OmutClip {
    sealed class Topology {
        public int[] indices;
        public float[] attrs;
    }
    sealed class Frame {
        public float[] state;
        public Topology topology;
        public short[] data;
    }
    Frame[] frames;
    Topology current;
    float[] buffer;
    public readonly Mesh mesh;
    public readonly float[] pose=new float[10];
    public OmutClip(string name){
        mesh=new Mesh{name=name};mesh.MarkDynamic();
        using(var f=new BinaryReader(File.OpenRead(OmutData.PathOf(name+".clip")))){
            frames=new Frame[f.ReadInt32()];
            Topology top=null;
            for(int j=0;j<frames.Length;j++){
                Frame frame=frames[j]=new Frame{state=new float[10]};
                for(int k=0;k<10;k++)frame.state[k]=f.ReadSingle();
                int count=f.ReadInt32(),size=f.ReadInt32();
                if(size==0)count=0;
                if(count>=0){
                    top=new Topology{attrs=new float[count*4],indices=new int[size]};
                    Buffer.BlockCopy(f.ReadBytes(count*16),0,top.attrs,0,count*16);
                    Buffer.BlockCopy(f.ReadBytes(size*4),0,top.indices,0,size*4);
                }
                frame.topology=top;
                int len=top.attrs.Length/4*6;
                frame.data=new short[len];Buffer.BlockCopy(f.ReadBytes(len*2),0,frame.data,0,len*2);
            }
        }
    }
    public void Sample(float t,OmutClip idle=null,float idleTime=0,float blend=0){
        float at=Clamp(t*24f,0,frames.Length-1);
        int i=(int)at;float k=at-i;
        Frame a=frames[i],b=frames[Min(i+1,frames.Length-1)];
        for(int j=0;j<10;j++)pose[j]=LerpUnclamped(a.state[j],b.state[j],k);
        if(a.topology!=b.topology)b=a;
        var top=a.topology;bool change=current!=top;current=top;
        int n=top.attrs.Length/4;
        Frame c=a,d=b;float u=0;
        if(idle!=null&&blend>0){
            float next=Clamp(idleTime*24,0,idle.frames.Length-1);
            int k0=(int)next;u=next-k0;
            c=idle.frames[k0];d=idle.frames[Min(k0+1,idle.frames.Length-1)];
            if(c.data.Length!=a.data.Length||d.data.Length!=a.data.Length)blend=0;
        }
        if(change){
            buffer=new float[n*10];
            for(int j=0;j<n;j++)for(int l=0;l<4;l++)buffer[j*10+3+l]=top.attrs[4*j+l];
        }
        for(int j=0;j<n;j++){
            for(int l=0;l<3;l++){
                int p=j*6+l;
                if(blend>0){
                    buffer[j*10+l]=Lerp(Lerp(a.data[p],b.data[p],k),Lerp(c.data[p],d.data[p],u),blend)/6000f;
                    buffer[j*10+l+7]=Lerp(Lerp(a.data[p+3],b.data[p+3],k),Lerp(c.data[p+3],d.data[p+3],u),blend)/32767f;
                    continue;
                }
                buffer[j*10+l]=LerpUnclamped(a.data[p],b.data[p],k)/6000f;
                buffer[j*10+l+7]=LerpUnclamped(a.data[p+3],b.data[p+3],k)/32767f;
            }
        }
        OmutData.Upload(mesh,buffer,change?top.indices:null);
    }
}
