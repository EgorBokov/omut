Shader "Omut/Blood" {
SubShader { Pass {
Cull Off ZWrite On ZTest LEqual
HLSLPROGRAM
#pragma target 4.0
#pragma vertex vert
#pragma fragment pixel

float3 eye;
float4 rot;
float2 res,lens;
float time,mirror;
sampler2D noiseMap;
float2 flip(float2 uv){return float2(uv.x,1-uv.y);}
float n(float2 p){return tex2D(noiseMap,p/256.).r;}
float fb(float2 p){return n(p)*.57+n(p*2.35)*.28+n(p*5.96)*.15;}
static const float3 moon=float3(-.052,.273,.9606);
static const float3 blood=float3(1.,.008,.002);
float3 ray(float2 tc){
 float2 x=(tc*2.-1.)/lens;
 float z=rot.w-x.y*rot.z;
 return normalize(float3(rot.x*z+rot.y*x.x,(x.y*rot.w+rot.z)*mirror,rot.y*z-rot.x*x.x));
}
float mist(float3 rd){
 float sky=clamp(1.0-max(0.,rd.y)*2.1,0.,1.);
 return .038+.8*sky*sky;
}
struct Vertex {float3 p:POSITION;float3 b:NORMAL;float4 c:TEXCOORD0;float extra:TEXCOORD1;};
struct Varyings {float4 clipPos:SV_POSITION;float3 pos:TEXCOORD0;float3 norm:TEXCOORD1;float4 data:TEXCOORD2;float3 orig:TEXCOORD3;};
float4 projectPoint(float3 d,float nearD) {
 float z=dot(d.xz,rot.xy),dep=z*rot.w+d.y*rot.z;
 return float4(float2(d.x*rot.y-d.z*rot.x,d.y*rot.w-z*rot.z)*lens,nearD,dep);
}


sampler2D reflection;
float4 ripples[6];

Varyings vert(Vertex v){
 Varyings o=(Varyings)0;
 float3 q=v.p;
 int kind=(int)(v.b.z+.5);
 o.data=float4(v.b.xy,kind,v.c.x);
 if(kind==2||kind==4) {
    float2 side=normalize(float2(q.z-eye.z,eye.x-q.x)+.0001);
    float w=sin(time*1.72+q.z*.48+q.x*.72)+.32*sin(time*3.1-q.x*.6);
    q.xz+=side*v.c.y+v.c.w*w*float2(1.,.42);
    q.y+=v.c.z;
 }
 o.pos=q-eye;q.y*=mirror;o.clipPos=projectPoint(q-eye,.075);return o;
}

float4 pixel(Varyings input):SV_Target {
 float3 local=input.pos;
 float3 p=eye+local;
 float3 d=normalize(local);
 float far=length(local);
 float wave=0.;
 for(int i=0;i<6;i++){
   float4 ring=ripples[i];
   float a=time-ring.z;
   if(a>0.&&a<3.){
     float f=length(p.xz-ring.xy)-a*1.38;
     wave+=ring.w*sin(f*19.)*exp(-abs(f)*4.3-a);
   }
 }
 float t=time*.49;
 float2 wind=float2(t*.66,t*.4);
 // The wave phases are world anchored. Fade unresolved octaves instead
 // of dividing the world coordinates by the camera distance.
 float2 xz=p.xz;
 float2 drift=float2(n(xz*.44+wind),n(xz*.32-wind))-.5;
 float2 q=xz+drift*float2(.47,.32);
 q.y+=.14*sin(q.x*1.8+t*1.2)+.052*sin(q.x*5.-t);
 float detail=1.-smoothstep(5.,30.,far);
 float broad=fb(q*float2(.54,1.67)-wind*.83);
 float fine=fb(q*float2(1.13,4.2)+wind);
 float riff=n(q*float2(2.6,13.)-wind*2.);
 float sw=lerp(broad,fine,detail);
 float dy=(sw-.5)*.135+(broad-.5)*.065+detail*(riff-.5)*.04+.055*wave;
 float2 delta=float2(.032*(broad+sw-1.)+wave*.012,dy)/(.72+far*.041);
 float2 uv=float2(input.clipPos.x,res.y-input.clipPos.y)/res;
 float2 sampleUV=flip(uv+delta);
 float2 radius=float2(1.8,2.2)/res;
 float3 reflected=tex2D(reflection,sampleUV).rgb*.4;
 reflected+=.15*(tex2D(reflection,sampleUV+radius).rgb+tex2D(reflection,sampleUV-radius).rgb
                  +tex2D(reflection,sampleUV+float2(-radius.x,radius.y)).rgb+tex2D(reflection,sampleUV+float2(radius.x,-radius.y)).rgb);
 float luma=max(reflected.r,reflected.g);
 float along=abs(d.x*moon.z-d.z*moon.x+delta.x*.62+drift.x*.026);
 float reeds=smoothstep(.04,.67,luma);
 float sheet=n(q*float2(1.38,6.6)+wind*.72);
 float crosswave=n(q*float2(.68,2.7)-wind*.83);
 float ridges=lerp(.5+(.57*crosswave+.43*broad-.5)*.78,sheet*.58+crosswave*.42,detail);
 float red=.165+.42*reeds+(ridges-.5)*.43+.06*(riff-.5)*detail;
 red+=.16*wave+.2*dy+.09*(sw-.5);
 float disc=smoothstep(.24,.91,reflected.r-reflected.g);
 float moonPath=exp(-along*14.)*smoothstep(.59,.94,d.z);
 red+=moonPath*(.04+smoothstep(.4,.69,ridges)*.57);
 red=lerp(red,.85+.14*sw,disc*.81);
 float sparks=moonPath*smoothstep(.61,.85,ridges+.12*wave+dy+drift.x*.12)*.85;
 return float4(blood*clamp(red,.04,1.)+((float3)(sparks)),1.);
}
ENDHLSL
} }
}
