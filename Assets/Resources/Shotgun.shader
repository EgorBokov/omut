Shader "Omut/Shotgun" {
SubShader { Pass {
Cull Off ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.0
#pragma vertex vert
#pragma fragment pixel
sampler2D atlas,noiseMap;
float4x4 pose;
float2 lens;
float casePlane,caseFade;
float support,handPosition,pulse,kindOverride,morph,shade,roomTone;
struct V {float3 p:POSITION;float3 b:NORMAL;float4 c:TEXCOORD0;float3 alt:TEXCOORD1;float3 altNormal:TEXCOORD2;};
struct O {float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 data:TEXCOORD2;float3 local:TEXCOORD3;};
O vert(V v){
 O o;
 o.local=lerp(v.p,v.alt,morph);
 o.p=mul(pose,float4(o.local,1)).xyz;
 o.clip=float4(o.p.xy*lens,casePlane>0?casePlane:.025,o.p.z);
 o.data=float4(v.b,v.c.x);
 o.n=mul((float3x3)pose,lerp(v.c.yzw,v.altNormal,morph));
 return o;
}
float stripe(float u,float w){return 1-smoothstep(w,w+.025,abs(frac(u+.5)-.5));}
float4 pixel(O o):SV_Target{
 float2 uv=o.data.xy;
 int k=(int)((kindOverride>0?kindOverride:o.data.z)+.5);
 float3 N=normalize(o.n),d=normalize(o.p);
 if(dot(d,N)>0)N=-N;
 float3 light=normalize(float3(-.6,.89,-.24));
 float rim=pow(saturate(1+dot(d,N)),3);
 float sun=saturate(dot(N,light));
 float sparkle=pow(saturate(dot(reflect(d,N),light)),15);
 float grain=tex2D(noiseMap,uv*float2(.21,.6)).r;
 float value=o.data.w*(.41+.65*sun+.1*grain);
 if(k==20||k==21){
   float3 c=tex2D(atlas,float2(uv.x,1-uv.y)).rgb;
   float luma=dot(c,float3(.3,.57,.13));
   if(k==21&&c.r>c.g*1.35&&c.g<.62)return float4(.66+.26*sun+.08*rim,.006,.003,1-caseFade);
   value=k==21?.37+.32*luma+.24*sun:.025+(.34+sun)*luma*1.55+.18*sun+.21*sparkle;
   if(k==20&&o.local.z>.154&&o.local.y<.024&&o.local.y>-.018&&abs(o.local.x)>.015)
      value*=.73+.27*smoothstep(.12,.22,frac(o.local.z*91));
   // Contact shadow where the fingers wrap around the wood and pump.
   if(k==20){
      float3 grip=(o.local-float3(-.018,.006,-.177))/float3(.025,.034,.044);
      float3 pad=(o.local-float3(-.022,.003,handPosition))/float3(.023,.026,.067);
      value*=1-.56*exp(-dot(grip,grip))-.67*support*exp(-dot(pad,pad));
   }
 }else if(k==22)value=shade*(.69+.38*sun)+.14*sparkle;
 else if(k==7){
   float2 a=uv*17;
   value*=.87-.32*step(.5,frac(a.x))-.26*step(.5,frac(a.y))+.36*(stripe(a.x,.028)+stripe(a.y,.028))-.16*(stripe(a.x-.21,.054)+stripe(a.y-.21,.054));
 }else if(k==14||k==8){
   float u=uv.x+.045*sin(uv.y)*sin(uv.y);
   float dorsal=smoothstep(.04,.77,cos(uv.y));
   float nail=dorsal*smoothstep(2.31,2.4,u)*(1-smoothstep(2.83,2.91,u))*(1-smoothstep(.46,.59,abs(sin(uv.y))));
   value+=.069+nail*.19-.13*dorsal*stripe(u,.032);
 }
 value+=.13*rim+.055*grain+.5*pulse;
 return float4(saturate(value*roomTone).xxx,1-caseFade);
}
ENDHLSL
} }
}
