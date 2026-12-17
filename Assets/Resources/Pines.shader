Shader "Omut/Pines" {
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


sampler2D leaves;float dread;float4 pursuit;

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

float4 shore;
float evidence,bladeShadow;
float4 pixel(Varyings input):SV_Target {
 float2 uv=input.data.xy;float3 local=input.pos;float shade=input.data.w;int kind=(int)(input.data.z+.5);
 float3 p=local+eye;
 if(mirror<0. && p.y<-.01)discard;
 float d=length(local);
 float3 dir=local/d;
 float value=shade;
 float ahead=dot(local.xz,pursuit.xy);
 float offset=abs(dot(local.xz,float2(pursuit.y,-pursuit.x)));
 float clearing=dread*(1.-smoothstep(.42,.93,offset))*(1.-smoothstep(pursuit.z,pursuit.z+1.,ahead));
 if(kind==2||kind==4){
   float4 a=tex2D(leaves,flip(uv));
   if(a.a<.32+clearing*.73)discard;
   value*=a.r;
 }else if(kind==1){
   float bark=fb(uv*float2(17.,3.)+p.xz);
   float crack=n(uv*float2(77.,6.)+float2(bark*4.,p.y*.5));
   value*=.25+.95*bark+.5*crack;
   value*=smoothstep(.18,.39,crack*.55+bark*.45)*.83+.17;
 }else if(kind==0){
   float soil=fb(p.xz*4.4);
   float detail=n(p.xz*40.);
   value*=.33+soil*.99+.31*detail;
   value+=.055*smoothstep(.75,.96,detail);
   value*=.7+.3*smoothstep(-.05,.44,p.y);
 }else if(kind==5){
   return float4(((float3)(value)),1.);
 }else if(kind==6){
   return float4(blood,1.);
 }
 float light=fb(p.xz*.52+float2(p.y*.54+time*.117,p.y*.31+time*.045));
 float shimmer=smoothstep(.23,.82,light);
 value*=.5+.84*shimmer;
 float across=1.-smoothstep(31.,39.,length(eye.xz-float2(2.,46.)));
 float fog=1.-exp(-d*(.023+.008*across));
 float low=exp(-abs(p.y-1.6)*.25);
 float fogBand=fb(float2((p.x+p.z*.37)*.13-time*.048,p.y*.63+time*.039));
 float moonlight=max(0.,dot(dir,moon));
 float distanceLuma=.16+.18*low+.18*shimmer+.12*moonlight;
 distanceLuma+=low*.36*(fogBand-.46);
 distanceLuma+=.08*sin(p.x*1.1-p.y*.27+time*.22+fogBand);
 float distant=smoothstep(36.,103.,d);
 if(distant>.0)distanceLuma=lerp(distanceLuma,.09+.14*low,distant);
 float lit=lerp(value,distanceLuma,fog);
 if(kind==0||kind==1){
   float glow=fb(p.xz*float2(1.34,.66)+float2(time*.23,-time*.105));
   lit+=.15*smoothstep(.31,.77,glow)*exp(-abs(p.y)*.87);
 }
 if(kind==4)lit*=.79; lit+=dread*.37*smoothstep(7.,23.,d)*exp(-abs(p.y-3.)*.126);
 if(dread>0.){
   float back=smoothstep(pursuit.z-.12,pursuit.z+1.6,ahead);
   float haze=exp(-offset*offset*.18)*back*exp(-abs(p.y-eye.y-2.)*.18);
   lit=lerp(lit,.91,haze*dread*.86);
   if(kind==0)lit*=.28+.72*smoothstep(.04,.62,length(float2(offset,(ahead-pursuit.w)*.75)));
 }
 if(kind==7)lit=shade+min(.15,d*.006);
 if(kind==0)lit+=.15*exp(-max(0.,p.y)*2.)*(.25+.75*shimmer);
 if(kind==0 && evidence>0. && length(p.xz-shore.xy)<1.9){
   float2 delta=p.xz-shore.xy;
   float2 a=float2(dot(delta,float2(shore.w,-shore.z)),dot(delta,shore.zw));
   float nearBank=1.-smoothstep(.42,1.88,length(a));
   float grit=fb(a*30.);
   lit=lerp(lit,.08+.29*lit+.25*grit,nearBank);
   float2 b=a-float2(-.215,.104);
   float2 paper=abs(float2(.946*b.x+.326*b.y,-.326*b.x+.946*b.y));
   float bag=length(max(float2(0,0),paper-float2(.12,.137)));
   float mask=length((a-float2(.078,.132))*float2(1.,.91));
   float2 k=a-float2(.165,-.132);
   float along=clamp(dot(k,float2(-.927,.375)),-.069,.263);
   float knife=length(k-along*float2(-.927,.375));
   float shadow=max(1.-smoothstep(.01,.077,bag),1.-smoothstep(.052,.15,mask));
   shadow=max(shadow,(1.-smoothstep(.012,.049,knife))*bladeShadow);
   lit*=1.-.94*shadow;
   float drops=n(a*89.);
   if(bag<.19 && a.y<.025 && grit+.25*drops>.92)return float4(blood*(.17+.29*drops),1.);
 }
 return float4(((float3)clamp(lit,0.,1.)),1.);
}
ENDHLSL
} }
}
