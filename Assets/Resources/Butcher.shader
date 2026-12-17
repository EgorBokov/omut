Shader "Omut/Butcher" {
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





sampler2D kraft,apron,steel;
float4 chase;
float proximity;

float4x4 headRotation,bodyRotation;
float3 stride,anchor;
float2 spin(float2 p,float a){return float2(p.x*cos(a)-p.y*sin(a),p.y*cos(a)+p.x*sin(a));}
Varyings vert(Vertex v){
 Varyings o=(Varyings)0;
 float3x3 head=(float3x3)headRotation,body=(float3x3)bodyRotation;
 float3 p=v.p,normal=v.b,N,worldPos,original;
 float2 part=v.c.zw,st=v.c.xy,uv;float occlusion=v.extra,cavity;int mat;

 original=p/13500.;
 mat=int(part.x+.5);uv=st;cavity=occlusion;
 float3 offset=original-float3(-.013,1.91,.198);
 float3 neck=float3(0.,-.158,-.10);
 bool mask=part.y==1.;
 if(chase.x==0. && part.y>1.5){
   float side=part.y==2.?-1.:1.;
   float weight=1.-smoothstep(.04,1.08,original.y);
   offset.xz+=stride.xy*(side*weight);
   offset.y+=weight*(1.91-anchor.y/.817+max(0.,stride.z*side));
 }
 float3 q=mask?mul(head,offset-neck)+mul(body,neck):mul(body,offset);
 N=mask?mul(head,normal):mul(body,normal);
 worldPos=anchor+.817*q;
 if(chase.x!=0.){
  float t=chase.y,run=chase.z;
  float3 p0=original;
  float3 n0=normal;
  if(part.y>1.5){
   bool leg=part.y<3.5;
   float signSide=leg?(part.y==2.?-1.:1.):(original.x<0.?-1.:1.);
   float f=sin(t)*signSide;
   float2 pivot=leg?float2(.975,0.):float2(1.59,0.);
   float a=run*(leg?-.62*f:.72*f-.35);
   if(leg){
    float k=run*max(0.,-cos(t)*signSide)*1.12*(1.-smoothstep(.41,.64,p0.y));
    p0.yz=float2(.51,0.)+spin(p0.yz-float2(.51,0.),k);
   }
   
   p0.yz=pivot+spin(p0.yz-pivot,a);
   n0.yz=spin(n0.yz,a);
  }
  p0.z+=run*(max(0.,p0.y-.95)*.194+max(0.,1.12-p0.y)*.17*float(part.y<.5));
  p0.x+=.048*sin(t)*run*smoothstep(.84,1.71,p0.y);
  p0.y+=run*(.051*cos(2.*t)-.025);
  worldPos=anchor+mul(body,p0);
  N=mul(body,n0);
 }

 o.pos=worldPos;o.norm=N;o.orig=original;o.data=float4(uv,mat,cavity);
 float3 d=worldPos-eye;
 if(chase.x==0.)d.x=-d.x;
 else d.y=worldPos.y*chase.x-eye.y;
 o.clipPos=projectPoint(d,chase.x==0.?.0245:.075);return o;
}

float4 pixel(Varyings input):SV_Target {
 float3 N=input.norm,worldPos=input.pos,original=input.orig;float2 uv=input.data.xy;float cavity=input.data.w;int mat=(int)(input.data.z+.5);
 if(chase.x<0. && worldPos.y<0.)discard;
 float3 nrm=normalize(N),v=normalize(eye-worldPos);
 float key=max(0.,dot(nrm,normalize(float3(.33,.86,.54))));
 float rim=max(0.,dot(nrm,normalize(float3(.74,.49,-.55))));
 float face=abs(dot(nrm,v));
 float side=pow(saturate(1.-face),3.);
 float ao=pow(abs(cavity),1.22);
 float value=.047+(.06+.14*key+.074*rim)*ao+.093*side;
 if(mat==0||mat==14){
   float paper=mat==0?tex2D(kraft,flip(uv)).r:.41;
   float lamp=max(0.,dot(nrm,normalize(float3(-.67,.59,.56))));
   value=.045+paper*(.19+.78*lamp+.24*key)*ao+.20*rim*rim+.13*side;
   if(mat==0&&original.z>.224){
    float2 h=(uv-float2(.5,.467))*float2(2.,1.);
    float e=length(float2((abs(h.x)-.415)*3.15,(h.y+.01*sign(h.x))*13.3));
    value*=.16+.84*smoothstep(.71,1.35,e);
   }
 }else if(mat==12)value=.012;
 else if(mat==13){return float4(blood*(.17+.83*proximity),1.);}
 else if(mat==1){
   float3 cloth=tex2D(apron,flip(uv)).rgb;
   value=.035+cloth.r*(.265+.32*key+.19*rim)*ao+.05*side;
   if(cloth.r-cloth.g>.105){return float4(blood*(.12+.35*cloth.r)*ao,1.);}
 }else if(mat==15||mat==9)value+=.19*ao;
 if(mat==2||mat==17){
   float3 blade=tex2D(steel,flip(uv)).rgb;
   if(blade.r-blade.g>.09){return float4(blood*(.3+.64*blade.r),1.);}
   value=mat==17?.96:.32+.49*blade.r+.14*key;
 }
 if(chase.x!=0.){
   if(mat==10||mat==11)value+=.27*ao;
   value+=.074*ao+.08*rim+.106*smoothstep(3.,16.,chase.w);
 }
 if(mat==0||mat==12||mat==14){
  float3 r=original-float3(-.023,1.91,.132);
  float2 q=float2((abs(r.x)-.058)*22.,(r.y+.119*r.x)*44.);
  float halo=exp(-dot(q,q))*smoothstep(.185,.24,original.z)*proximity;
  return float4(((float3)(value))+blood*halo*.64,1.);
 }
 return float4(((float3)(value)),1.);
}
ENDHLSL
} }
}
