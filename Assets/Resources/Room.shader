Shader "Omut/Room" {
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
static float3 pos;


sampler2D album,video,reflection;
float glassX;
float playback,opened,power;
float band(float x,float w){return 1.-smoothstep(w,w+.024,abs(frac(x+.5)-.5));}
float lamp(float3 normal,float3 lightPos,float fall){
 float3 l=lightPos-pos;return (.08+max(0.,dot(normal,normalize(l))))/(1.+fall*dot(l,l));
}
float boxShadow(float2 size,float2 at,float softness){
 return smoothstep(0.,softness,length(max(((float2)(0.)),abs(pos.xz-at)-size)));
}

float4x4 pose;
float3 pointPos;
Varyings vert(Vertex v){
 Varyings o=(Varyings)0;
 o.pos=pointPos+mul((float3x3)pose,v.p);
 o.norm=mul((float3x3)pose,v.c.yzw);
 o.data=float4(v.b.xy,v.b.z,v.c.x);
 float3 d=o.pos-eye;d.x*=mirror;
 o.clipPos=projectPoint(d,.0245);return o;
}

float4 pixel(Varyings input):SV_Target {
 float3 N=input.norm;float2 uv=input.data.xy;float tint=input.data.w;int kind=(int)(input.data.z+.5);pos=input.pos;
 if(mirror<0. && (pos.x<=glassX+.001 || kind==39))discard;
 if(kind==39){
  float2 edge=min(uv,1.-uv)*float2(1.392,1.954);
  float border=min(edge.x,edge.y);
  float2 px=float2(input.clipPos.x,res.y-input.clipPos.y)/res;
  float3 reflected=tex2D(reflection,flip(px)).rgb;
  float spots=fb(uv*float2(110.,167.));
  float dust=n(uv*float2(380.,528.));
  float age=1.-smoothstep(.0,.118,border);
  float stain=smoothstep(.57,.84,spots+.25*dust)*age*age;
  float bevel=.16*(1.-smoothstep(.0,.012,border));
  float haze=.018+.035*spots+.012*dust;
  float3 silver=reflected*(.92-.33*age)+haze+bevel;
  silver=lerp(silver,((float3)(.09+.33*dust)),stain);
  if(reflected.r-reflected.g>.08)silver=reflected;
  return float4(silver,1.);
 }
 float3 norm=normalize(N);
 float3 d=normalize(pos-eye);
 float3 p=pos;
 float2 wall=float2(p.x+p.z,p.y);
 float2 plane=abs(norm.y)>.6?p.xz:wall;
 float grain=fb(plane*float2(34.,14.));
 float noise=n(plane*189.);
 float roll=.92+.05*sin(time*41.)+.03*sin(time*27.3);
 if(kind==9){ // CRT glass
   float2 s=uv*2.-1.;float2 a=uv+s*dot(s,s)*.012;
   float border=max(abs(a.x-.5),abs(a.y-.5));
   float scan=sin(a.y*372.);
   float v=n(floor(a*float2(210.,147.))+floor(time*23.)*47.);
   float snow=.263+.61*v+scan*.067+.17*band(a.y+time*.12,.028);
   float3 image=tex2D(video,float2(.5+(a.x-.5)*.8,a.y)).rgb;
   float3 pix=lerp(((float3)(snow*roll)),image*(.94+.08*scan),playback);
   pix*=.99-.14*dot(s,s);
   return float4(lerp(((float3)(.115)),pix,1.-smoothstep(.497,.503,border)),1.);
 }
 if(kind==10){ // window, with a distant sky behind a nearer treeline
   float3 md=normalize(float3(-.477,.145,1.));
   float dist=length(d-md);
   float2 m=(d.xy-md.xy)*63.;
   float cloud=fb(float2(d.x*9.+time*.038,d.y*52.));
   float a=fb(m)*.65+fb(m*3.3)*.35;
   float sky=.095+.29*cloud+.44*exp(-abs(d.y)*5.);
   float3 c=((float3)(sky))*(1.-.86*exp(-dist*5.))+blood*.5*exp(-dist*5.);
   if(dist<.079)c=blood*(.88+.32*a-.16*smoothstep(.55,.74,a)-.12*smoothstep(.065,.088,dist));
   c*=1.-.48*smoothstep(.60,.78,cloud);
   float tx=frac(.48+(p.x+5.*d.x)*.057);
   float ty=clamp(.50-(p.y-1.6+d.y*7.)*.32,.002,.998);
   float pine=tex2D(album,flip((float2(tx,ty)+float2(3.,1.))/4.)).r;
   c=lerp(c,((float3)(.07)),pine);
   c+=.012*noise;
   return float4(c,1.);
 }
 if(kind==11){return float4(blood*tint,1.);}
 if(kind==12){return float4(((float3)(tint)),1.);}
 if(kind==13){return float4(((float3)(.018)),1.);}
 float tv=lamp(norm,float3(.01,1.4,2.14),.86)*roll*power;
 float windowLight=lamp(norm,float3(-1.96,2.1,3.04),.41);
 float side=lamp(norm,float3(2.62,1.94,-1.23),.63);
 float doorLight=lamp(norm,float3(2.23,1.58,2.64),.8);
 float light=.125+.054*norm.y+tv*.962+windowLight*.74+side*.63+doorLight*.46;
 float ao=1.;
 float alb=tint;
 float spec=0.;
 if(kind==1){ // oak
  float a=abs(norm.y)>.6?p.x:wall.x,b=abs(norm.y)>.6?p.z:p.y;
  float wood=fb(float2(a*48.+sin(b*5.+a*7.)*.56,b*3.6));
  alb*=.65+.65*wood+.15*noise;
 }else if(kind==2){ // wallpaper
  float a=wall.x*5.,b=wall.y*5.;
  float pattern=band(a,.048)+.4*band(a+.13,.018)+.7*band(abs(frac(a)-.5)+abs(frac(b)-.5)-.26,.022);
  alb*=.73+.24*grain+.14*noise-.22*pattern;
  ao*=.53+.47*smoothstep(.9,1.63,p.y);
  ao*=1.-.31*smoothstep(2.42,2.91,p.y);
 }else if(kind==3){ // parquet and cast shadows
  float2 q=float2(p.x/.18, p.z/1.26+floor(p.x/.18)*.37);
  alb*=.57+.56*fb(p.xz*float2(71.,4.))+.18*n(floor(q))-.34*band(q.x,.012)-.2*band(q.y,.003);
  spec=.15*pow(max(0.,dot(reflect(d,norm),normalize(float3(-1.9,1.8,3.)-p))),10.);
 }else if(kind==4){ // faded woven carpet
  float2 a=abs(p.xz-float2(-.28,.58))/float2(1.59,1.49);
  float border=max(a.x,a.y);
  float design=abs(frac(p.x*3.)-.5)+abs(frac(p.z*3.)-.5);
  alb*=.71+.28*noise+.32*band(design-.36,.048)+.5*band(border*15.,.11)*step(.76,border)+.55*band(length(a)*7.,.07)*step(length(a),.38);
 }else if(kind==5){ // brushed metal
  spec=.1+.39*pow(1.-abs(dot(d,norm)),3.)+.4*pow(max(0.,dot(reflect(d,norm),normalize(float3(0.,2.55,1.)-p))),14.);
 }else if(kind==6){ // fabric
  alb*=.58+.49*grain+.29*noise;
 }else if(kind==7){ // flannel, UVs follow the sleeve rings
  float2 a=uv*17.;
  float base=.86-.32*step(.5,frac(a.x))-.26*step(.5,frac(a.y));
  float crossLine=band(a.x,.028)+band(a.y,.028);
  alb*=base+.36*crossLine-.16*(band(a.x-.21,.054)+band(a.y-.21,.054))+.15*noise;
  light=.47+max(dot(norm,normalize(float3(-.6,.72,-.36))),0.)*.56+.185*tv;
  if(mirror<0.)light*=.29+.32*smoothstep(.88,1.46,p.y);
 }else if(kind==8||kind==14||kind==15){
  float t=uv.x,a=uv.y,s=sin(a),c=cos(a);
  float dorsal=smoothstep(.04,.77,c);
  float3 key=normalize(float3(-.54,.76,-.38));
  float sky=max(0.,dot(norm,key)),facing=clamp(dot(norm,-d),0.,1.);
  float grain=n(float2(t*(kind==15?78.:36.),a*22.))-.5;
  light=.254+.074*tv+.086*windowLight+.606*sky+.148*max(0.,dot(norm,normalize(float3(.71,.43,-.54))));
  if(p.x< -1.7){
   // The lamp catches the back of the hand. The palm faces the silvered side.
   float keySide=max(0.,dot(norm,normalize(float3(.86,.43,-.27))));
   light+=smoothstep(1.7,2.4,-p.x)*(mirror<0. ? .196+.30*facing+.07*sky : .061+.425*keySide);
  }
  alb*=.96+.12*grain;
  spec=.035*pow(1.-facing,3.);
  if(kind!=15){
   float finger=kind==8?0.:1.;
   float u=t+.045*s*s+.012*sin(6.*s)+.016*grain;
   float crease=0.;
   for(int j=1;j<=2;j++){
    float q=(u-float(j))*(j==1?1.22:1.);
    float pair=exp(-pow(abs(q-.073)*38.,2.))+.84*exp(-pow(abs(q+.064)*41.,2.));
    float arc=exp(-pow(abs(q)*34.,2.))+.61*pair*dorsal;
    crease+=arc*(j==1?.69+.31*finger:1.);
   }
   alb*=1.-.39*crease*(.03+.97*c*c*c*c);
   float hollow=smoothstep(.29,.76,t)*(1.-smoothstep(2.2,2.7,t));
   alb*=1.-.29*hollow*(1.-abs(c));
   // Recessed cuticle, curved corners, slender free edge.
   float base=2.314+.046*finger+.111*s*s;
   float edge=2.887-.076*s*s+.009*sin(s*6.);
   float v=clamp((t-base)/(edge-base),0.,1.);
   float width=.55+.108*sin(v*2.52)+.014*finger;
   float border=max(abs(s)-width,max(base-t,t-edge)*2.);
   float bed=dorsal*(1.-smoothstep(-.032,.04,border));
   float roll=dorsal*exp(-pow(abs(border-.054)*12.,2.));
   alb*=1.-.54*roll;
   float crescent=(1.-smoothstep(.05,.17,v+.27*s*s));
   float shine=exp(-pow(abs(s+.22)*7.,2.));
   float shineLine=smoothstep(.866,.961,v);
   alb=lerp(alb,.663-.092*s*s+.077*crescent+.044*grain,bed);
   spec+=bed*(.036+.081*shine+.172*shineLine);
   ao*=1.-.36*finger*(1.-smoothstep(.33,.86,t))*(1.-abs(c));
  }else{
   float ridge=cos((s+.25)*12.566);
   float hollow=smoothstep(.32,.93,t)*dorsal;
   alb*=1.-.34*hollow*(.5-.5*ridge);
   float branch=abs(s-.076-1.32*(t-.46)-.048*sin(13.*t));
   float vein=min(abs(s-.10-.16*sin(5.8*t)-.037*sin(18.*t)),branch+.32*(1.-smoothstep(.35,.52,t)));
   float relief=smoothstep(.12,.35,t)*(1.-smoothstep(.65,.86,t))*dorsal;
   alb*=1.-.17*relief*(1.-smoothstep(.012,.048,vein));
   alb+=.071*relief*exp(-pow(abs(vein-.07)*42.,2.));
   float fold=abs(t-.634+.124*s+.063*s*s);
   float web=abs(t-.858-.033*cos(12.*s));
   alb*=1.-.165*(1.-dorsal)*(1.-smoothstep(.002,.021,min(fold,web)));
   ao*=.67+.33*smoothstep(.038,.19,t);
  }
 }else if(kind>=16){
  uint ide=(uint)(kind-16);
  float3 print=tex2D(album,flip((float2(float(ide%4u),float(ide/4u))+clamp(uv,.002,.998))/4.)).rgb;
  if(print.r-print.g>.18){return float4(blood*print.r,1.);}
  alb*=print.r;
  light=max(light,ide==0?.97:.56);
 }
 if(mirror<0. && (kind==8||kind==14||kind==15))alb*=.32+.68*smoothstep(.86,1.32,p.y);
 if(kind==3||kind==4){
  if(mirror<0.){
   float2 delta=p.xz-float2(2.*glassX-eye.x,eye.z);
   ao*=.24+.76*smoothstep(.04,.62,length(delta));
  }
  ao*=.36+.64*boxShadow(float2(.43,.29),float2(-.31,1.22),.46);
  ao*=.29+.71*boxShadow(float2(.82,.31),float2(0,2.8),.44);
  ao*=.25+.75*boxShadow(float2(.52,.46),float2(0,-1.),.45);
  ao*=.29+.71*boxShadow(float2(.4,1.05),float2(-2.815,1.941),.38);
  ao*=.4+.6*smoothstep(.01,.58,3.24-abs(p.x));
  ao*=.42+.58*smoothstep(.0,.52,min(3.43-p.z,p.z+1.94));
  ao*=.3+.7*boxShadow(float2(.34,1.04),float2(-2.87,.46),.42);
  float2 q=p.xz-float2(-1.72,2.9);
  float beam=1.-smoothstep(.47,.67,abs(q.x+.52*q.y));
  light+=beam*(.17+.28*band(q.y*4.4,.15))*smoothstep(-2.8,-.25,q.y);
  light+=(.19+.57*opened)*(1.-smoothstep(.36,.64,abs(p.x-2.15)))*smoothstep(1.4,3.4,p.z);
 }
 if(kind==2||kind==1)ao*=.5+.5*smoothstep(.0,.34,p.y);
 float rim=.11*pow(1.-abs(dot(norm,d)),3.);
 if(kind==2)ao*=.79;
 if(kind==1&&abs(p.y-.7175)<.004&&abs(p.x+.32)<.59&&abs(p.z-1.22)<.34){
   ao*=.38+.62*boxShadow(((float2)(.048)),float2(-.712,1.465),.136);
   ao*=.66+.34*boxShadow(float2(.16,.18),float2(-.577,1.187),.04);
 }
 if(kind==1&&p.z>3.1&&p.z<3.41&&p.x>1.5&&p.x<2.66){
   ao*=.5+.5*boxShadow(float2(.11,.06),float2(2.42,3.21),.15);
 }
 float value=.047+alb*light*ao+spec+rim*.73;
 return float4(((float3)clamp(value,0.,1.)),1.);
}
ENDHLSL
} }
}
