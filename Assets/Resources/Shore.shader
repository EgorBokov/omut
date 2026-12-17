Shader "Omut/Shore" {
SubShader { Pass {
Cull Off ZWrite On ZTest LEqual
HLSLPROGRAM
#pragma target 4.0
#pragma vertex vert
#pragma fragment pixel
sampler2D noiseMap,kraft;
float4x4 pose;
float2 lens;
float item;
struct V {float3 p:POSITION;float3 b:NORMAL;float4 c:TEXCOORD0;float ao:TEXCOORD1;};
struct O {float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float4 data:TEXCOORD3;};
O vert(V v){
 O o=(O)0;
 float3 q=v.p;
 if(item==1){
   // Use only paper, folded edges and dark sockets from the antagonist.
   if(v.c.w!=1 || v.c.z==13)return o;
   q=(q/13500.-float3(-.013,1.91,-.025))*float3(.78,.78,.32);
   q.z+=.008*sin(q.y*41.+q.x*8.);
   o.data=float4(v.c.xy,v.c.z,v.ao);
 }else o.data=float4(v.b,v.c.x);
 o.local=q;
 o.p=mul(pose,float4(q,1)).xyz;
 o.n=mul((float3x3)pose,item==1?v.b:v.c.yzw);
 o.clip=float4(o.p.xy*lens,.075,o.p.z);
 return o;
}
float grain(float2 uv){return tex2D(noiseMap,uv/256).r;}
float4 red(float light){return float4(light,.008,.003,1);}
float4 white(float light){return float4(light.xxx,1);}
float4 pixel(O o):SV_Target {
 float3 n=normalize(o.n),v=normalize(-o.p);
 if(dot(v,n)<0)n=-n;
 float diffuse=saturate(dot(n,normalize(float3(-.42,.78,-.47))));
 float fres=pow(saturate(1-dot(n,v)),2.);
 float3 p=o.local;
 int mat=int(o.data.z+.5);
 float2 q=p.xy;
 float f=grain(q*45)+.45*grain(q*173);
 if(item==1){
    if(mat==12)return white(.014);
    float2 uv=o.data.xy;
    float paper=mat==14?.41:tex2D(kraft,float2(uv.x,1-uv.y)).r;
    float light=.105+(.48+.65*diffuse)*paper*o.data.w+.13*fres;
    float2 eye=float2((abs(q.x+.007)-.050)/.026,(q.y+.10*q.x)/.012);
    if(p.z>.07 && length(eye)<1.02+.14*f)return white(.012);
    float stain=length((q-float2(.093,-.126))*float2(1.,1.35));
    if(p.z>.042 && (stain<.085*f || (q.y<-.057 && f>1.23)))return red(.23+.35*f);
    return white(light*.83);
 }
 if(mat==5){
    float2 a=float2(abs(q.x),q.y);
    float2 orbit=(a-float2(.036,.024))/float2(.024,.012);
    orbit.y-=.14*orbit.x;
    float mouth=length((a-float2(0,-.051))/float2(.024,.004));
    float nostril=length((a-float2(.009,-.023))/float2(.004,.003));
    float hole=min(min(length(orbit),mouth),nostril);
    if(hole<1.)return white(.012);
    float stain=.22+.51*f+q.x*3.1-q.y*2.7;
    float drip=abs(q.x-.046-.003*sin(q.y*193.)-.003*f);
    if(stain>1.01 || (drip<.005 && q.y<.022 && q.y>-.073) || (f>1.22 && q.y<.061))
        return red(.3+.48*f);
    float chip=grain(q*560);
    float shade=(.42+.41*diffuse+.10*chip+.1*fres)*smoothstep(.75,1.8,hole);
    return white(shade*(.66+.36*smoothstep(-.046,.01,p.z-.04)));
 }
 float2 steel=p.zy;
 float fine=grain(steel*float2(41,1432));
 float band=dot(reflect(-v,n),normalize(float3(.14,.43,.88)));
 float gleam=pow(saturate(band*.5+.5),9);
 if(mat==3)return white(.105+.17*diffuse+.064*fine+.17*fres);
 if(mat==4)return white(.41+.33*diffuse+.28*gleam);
 float stains=grain(steel*56)+.4*grain(steel*225);
 float border=p.z*.23-p.y+.021*stains+.003*fine;
 if(border>.062 || (p.z>.082 && stains>1.12))return red(.37+.35*stains+.2*gleam);
 if(mat==2)return white(.94);
 return white(.44+.23*diffuse+.43*gleam+.14*fine+.13*sin(steel.x*26.+n.x*12));
}
ENDHLSL
} }
}
