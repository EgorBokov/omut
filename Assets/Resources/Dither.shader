Shader "Omut/Dither" {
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

sampler2D frame;
float fear,opening,dark;
float bayer(float2 pix){
 float2 a=floor(pix);
 float b=0.;
 for(int i=0;i<3;i++){
   float2 q=fmod(a,2.);
   b+=(fmod(q.x+q.y,2.)*.5+q.y*.25)*exp2(-2.*float(i));
   a=floor(a/2.);
 }
 return b+.0078125;
}

Varyings vert(Vertex v){
 Varyings o=(Varyings)0;
 o.clipPos=float4(v.p.xy,.0001,1);o.data.xy=v.p.xy*.5+.5;return o;
}

float4 pixel(Varyings input):SV_Target {
 float2 st=input.data.xy;
 float3 c=tex2D(frame,st).rgb;
 float r=length((st-.5)*float2(1.04,1.1));
 float v=1.-(.8+fear*.18)*smoothstep(.29,.76-fear*.11,r);
 float thresh=bayer(float2(input.clipPos.x,res.y-input.clipPos.y));
 float brightness=max(c.r,c.g);
 float redMask=c.r-c.g;
 float lum=clamp((brightness-.145)*1.25+.07,0.,1.);
 if(redMask>.025)lum=brightness;
 float lid=abs(st.y-.5)+pow(abs(st.x-.5),2.)*(.54-.25*opening);
 float slit=smoothstep(lid,lid+.034,opening*.74);
 float w=step(thresh,lum*v*slit*(1.-dark));
 bool isred=redMask>.024 && thresh>=c.g*v*.99;
 float3 ink=isred?float3(.932,.059,.038):float3(.96,.961,.935);
 return float4(ink*w,1.);
}
ENDHLSL
} }
}
