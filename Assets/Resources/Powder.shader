Shader "Omut/Powder" {
SubShader { Pass {
Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.0
#pragma vertex vert
#pragma fragment pixel
sampler2D noiseMap;
float2 lens;
float4 center;
float age,strength,seed;
struct I {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
I vert(float3 p:POSITION){
 I o;o.uv=p.xy;
 float3 q=center.xyz+float3(p.xy*center.w,0);
 o.clip=float4(q.xy*lens,.025,q.z);return o;
}
float grain(float2 p){return tex2D(noiseMap,p/256).r;}
float4 pixel(I i):SV_Target{
 float2 q=i.uv;
 float2 p=q*3+float2(seed*31,-age*2);
 float f=.55*grain(p)+.33*grain(p*2.7)+.12*grain(p*6);
 float r=length(q);
 if(seed<0){
   float spokes=abs(sin(atan2(q.y,q.x)*5+2*f));
   float ray=max(0.,1-r*(1.3+spokes*2.6))*(.5+f);
   return float4(1,.95,.89,saturate(ray*strength*4));
 }
 float m=saturate((.95-r)*1.62)*smoothstep(.15,.83,f);
 return float4(.83,.83,.8,m*strength);
}
ENDHLSL
} }
}
