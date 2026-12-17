Shader "Omut/Night" {
SubShader { Pass {
Cull Off ZWrite Off ZTest Always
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



Varyings vert(Vertex v){
 Varyings o=(Varyings)0;
 o.clipPos=float4(v.p.xy,.0001,1);o.data.xy=v.p.xy*.5+.5;return o;
}

float4 pixel(Varyings input):SV_Target {
 float2 st=input.data.xy;
 float3 d=ray(st);
 float h=max(.02,d.y), dist=length(d-moon);
 float2 p=d.xz/(h+.08);
 float sky=mist(d);
 float halo=exp(-dist*5.5);
 float t=time*.039;
 float clouds=smoothstep(.35,.8,fb(p*float2(1.2,3.8)+float2(t,0.)));
 sky=sky*(.86+.25*clouds)+(.07+halo*.17)*clouds;
 float3 c=((float3)(sky))*max(.04,1.-1.05*halo)+blood*(.4*halo+.14*exp(-abs(dist-.084)*36.));
 if(dist<.084){
   float2 m=(d.xy-moon.xy)*70.;
   float crater=fb(m)*.65+fb(m*3.3)*.35;
   float val=.83+.43*crater-.12*smoothstep(.064,.086,dist)-.18*smoothstep(.55,.74,crater);
   c=blood*val;
 }
 float band=fb(float2(d.x*7.+t,d.y*64.+d.z*3.));
 c*=1.-.55*smoothstep(.58,.8,band)*smoothstep(.08,.16,d.y);
 return float4(c,1.);
}
ENDHLSL
} }
}
