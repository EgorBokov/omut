Shader "Omut/Epilogue" {
SubShader { Pass {
Cull Off ZWrite Off ZTest Always
HLSLPROGRAM
#pragma target 4.0
#pragma vertex vert
#pragma fragment pixel
float2 res,outputSize;
float time,air,dim,mode,rollTop,rollHeight,rollWidth,limit;
sampler2D src,credits;
struct V {float4 p:SV_POSITION;};
V vert(float4 p:POSITION){V o;o.p=float4(p.xy,.1,1);return o;}
static const float bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
float3 watch(float2 px){
 float grow=smoothstep(.41,2.38,time);
 float sz=min(res.x*.094,res.y*.113)*(.85+.15*grow+.013*air);
 float blink=fmod(time+13.43-7.5,13.43);
 float shut=smoothstep(0,.068,blink)*(1-smoothstep(.10,.274,blink));
 float cx=res.x*.5+sz*(.018*sin(time*.71)+.011*sin(time*1.7));
 float cy=res.y*.444+sz*(.034*sin(time*2.9)-air*.044);
 float side=px.x<cx?-1:1;
 float u=abs(px.x-cx)/sz-1.515;
 float v=(px.y-cy)/sz-side*.031+.105*u;
 float height=grow*(1-.982*shut)*(.981+.041*sin(time*.8+side*.41));
 float span=sqrt(max(0.,1-u*u));
 float hi=-height*span*(.312-.045*u)+.022*(1-u*u);
 float lo=height*span*(.198+.041*u)+.022*(1-u*u);
 float bright=(.186+.08*air)*exp(-2.39*u*u-13*v*v)*height;
 if(abs(u)<1 && v>hi && v<lo){
   float glow=exp(-9*(u+.08)*(u+.08)-19*v*v);
   bright+=grow*(.56+.42*glow+.095*span+.13*air);
   if(v-hi<.039||lo-v<.022)bright*=.72;
 }
 int index=((int)px.x&3)+4*((int)px.y&3);
 return bright>(bayer[index]+.5)/16?float3(bright>.44?244:148,bright>.85?20:5,6)/255.:0;
}
float3 blur(float2 uv,float2 stepUV){
 float3 sum=0;
 [unroll]for(int i=-7;i<=7;i++)sum+=tex2D(src,uv+i*stepUV).rgb*exp(-i*i*.08);
 return sum*.1600;
}
float4 pixel(V i):SV_Target{
 float2 uv=i.p.xy/outputSize;
 if(mode<.5)return float4(watch(floor(float2(uv.x,1-uv.y)*res)),1);
 if(mode<1.5)return float4(blur(uv,float2(1.4*dim/outputSize.x,0)),1);
 float3 eyes=blur(uv,float2(0,1.4*dim/outputSize.y))*(1-.4*dim);
 float y=1-uv.y;
 float2 q=float2(.5+(uv.x-.5)/rollWidth,1-(y-rollTop)/rollHeight);
 float edge=smoothstep(0,.17,y)*smoothstep(0,.18,limit-y);
 if(y>limit||q.y<=0||q.y>=1||q.x<0||q.x>1)return float4(eyes,1);
 float text=0;
 float2 dy=float2(0,(1-edge)*.006/rollHeight);
 [unroll]for(int j=-7;j<=7;j++)text+=tex2Dlod(credits,float4(q+dy*j,0,0)).a*exp(-j*j*.08);
 return float4(lerp(eyes,1.,saturate(text*.16*edge)),1);
}
ENDHLSL
} }
}
