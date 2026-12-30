Shader "Strait/River delta" {
 Properties {
    _BaseMap("Ground",2D)="gray"{}
    [Normal]_BumpMap("Relief",2D)="bump"{}
    _Survey("Estuary survey",2D)="gray"{}
    _RoadDetail("Lane centre and crossing marks",2D)="black"{}
    _Ports("Command compounds",Vector)=(0,0,0,0)
    _Reach("Irregular coast",Float)=0
    _Sediment("Alluvial beds",2D)="gray"{}
    _SeaState("Sea state",Float)=0
    _Swell("Open water slopes",2D)="gray"{}
 }
 SubShader {
    Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
    Pass {
        Name "Shelf"
        Tags{"LightMode"="UniversalForwardOnly"}
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
        #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
        #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
        #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
        #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
        #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
        #pragma multi_compile_fragment _ _FOG_ANALYTIC
        #pragma multi_compile _ _EXPOSURE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareExposureTexture.hlsl"
        TEXTURE2D(_Sediment); SAMPLER(sampler_Sediment);
        TEXTURE2D(_RoadDetail); SAMPLER(sampler_RoadDetail);
        float4 _Ports;
        float _Reach, _SeaState;
        TEXTURE2D(_Swell); SAMPLER(sampler_Swell);
        TEXTURE2D(_Survey); SAMPLER(sampler_Survey);
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        struct Input{float4 p:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;};
        struct Vertex{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;half3 normal:TEXCOORD2;};
        Vertex vert(Input i){
            Vertex o;o.world=TransformObjectToWorld(i.p.xyz);o.pos=TransformWorldToHClip(o.world);o.uv=i.uv;o.normal=TransformObjectToWorldNormal(i.normal);return o;
        }
        half4 frag(Vertex i):SV_Target{
            float2 p=i.world.xz;
            float2 field=p/lerp(float2(256,192),float2(384,304),_Reach)+.5;
            half4 path=0;
            if(_Reach>.5)path=SAMPLE_TEXTURE2D(_RoadDetail,sampler_RoadDetail,field);
            half4 survey=SAMPLE_TEXTURE2D(_Survey,sampler_Survey,field);
            float bank=(survey.r-.5)*21;
            float road=(survey.g-.5)*12;
            float marsh=(survey.b-.5)*15;
            half grove=survey.a;
            float footprint=max(.031,max(fwidth(p.x),fwidth(p.y)));
            float2 warp=mul(float2x2(.84,-.54,.54,.84),p);
            // Mirrored local patches avoid repeating road paint from the original coast atlas.
            float2 uv=abs(frac(warp*.0306)*2-1)*.127+float2(.029,.417);
            float2 uv2=abs(frac(p.yx*.013+float2(.19,.67))*2-1)*.115+float2(.037,.429);
            half3 grit=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv,.26).rgb;
            half moss=SAMPLE_TEXTURE2D_BIAS(_BaseMap,sampler_BaseMap,uv2,.46).g;
            half3 bump=UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_BumpMap,sampler_BumpMap,uv,.51));
            half4 stone=SAMPLE_TEXTURE2D(_Sediment,sampler_Sediment,p*.0381);
            half4 detail=SAMPLE_TEXTURE2D(_Sediment,sampler_Sediment,warp*.0132);
            half grain=saturate(.52*stone.g+.38*detail.g+.1*stone.a);
            half turf=grove+(stone.r-.5)*.38+(detail.r-.5)*.38+(grain-.5)*.27;
            half heather=smoothstep(.43,.75,turf);
            half scree=smoothstep(.16,.435,turf);
            half3 meadow=lerp(half3(.035,.069,.045),half3(.112,.107,.045),heather);
            half3 colour=lerp(half3(.055,.049,.042),meadow,scree);
            colour*=.29+.91*grain+.24*moss+.28*stone.a;
            colour*=lerp(half3(.68,.84,1),half3(1.07,.97,.77),smoothstep(.22,.78,detail.r));
            colour+=max(0,grit.r-grit.b-.19)*half3(.09,.056,.015);
            half smooth=.22;
            half relief=.52;
            half ink=grain-.49;
            float weather=grove+ink*.63+.31*(stone.r-.5);
            // Wet sedge and braided mud on both approaches to the fords.
            float bog=1-smoothstep(-1.27,1.62,marsh+ink*1.82+(stone.r-.5)*2.2);
            half wet=bog*(1-smoothstep(.33,.59,weather+.25*(detail.r-.5)));
            colour=lerp(colour,half3(.071,.044,.028)*(.48+.86*grain),bog*.78);
            colour=lerp(colour,half3(.021,.06,.068),wet*.86);
            smooth+=wet*.51;
            // Pressure tracks wear the crown of the road before the shoulders.
            float worn=road+ink*.92+.52*(grove-.5)+(stone.r-.5)*1.1+(stone.a-.5)*.24;
            float dust=1-smoothstep(-.22,1.68,worn);
            float paved=1-smoothstep(-.17,.27,worn);
            half3 earth=half3(.113,.095,.064)*(.4+.73*grain+.5*stone.a);
            half3 pavement=half3(.039,.043,.046)*(.4+.71*grain+.44*stone.r);
            colour=lerp(colour,earth,dust*.71);
            float shoulder=abs(road+.47);
            float tyres=min(abs(road+1.46+ink*.11),abs(road+.93+ink*.1));
            half stain=1-smoothstep(.05,.42+footprint,tyres);
            pavement*=1-.27*stain-.53*stone.b;
            pavement=lerp(pavement,earth,smoothstep(.56,.94,weather)*(.17+.41*dust));
            half thin=1-smoothstep(.035,.105+footprint,shoulder);
            float along=abs(p.x);
            float lateral=min(abs(p.y),abs(abs(p.y)-49));
            float trunk=1-smoothstep(52,59,along);
            float dash=(1-smoothstep(.044,.103+footprint,lateral))*smoothstep(.3,.45,frac((along+.7)/4.16));
            if(_Reach>.5){
                trunk=1;
                dash=(1-smoothstep(.064,.231+footprint,path.r*4))*smoothstep(.31,.74,path.g);
            }
            float ochre=(.62*thin+dash*trunk)*saturate(.37/footprint)*saturate(.41+ink*2.12+stone.r*.19-.16*stone.a);
            pavement+=half3(.188,.129,.052)*ochre;
            // Worn chevrons, transverse stop bars, and faded edge hatching
            // identify the fast route where the carriageway flares out.
            float2 local=p*(p.x>0?-1:1);
            float lane=clamp(round(local.y/49),-1,1);
            float ramp=abs(local.x+32-2*lane)-9;
            if(_Reach>.5){
                half erode=saturate(.42+ink*2.72+stone.r*.29)*saturate(.20/footprint);
                pavement+=half3(.185,.18,.14)*path.b*erode;
            }else if(ramp>-.2 && ramp<13 && road<0){
                float u=abs(local.y-49*lane);
                float guide=abs(u-1.57);
                half V=1-smoothstep(.115,.204+footprint,abs(frac((ramp-.79*guide)*.405)-.54));
                V*=1-smoothstep(.69,1.01,guide);
                V*=smoothstep(1.5,2.35,ramp)*(1-smoothstep(5,7,ramp));
                half paint=1-smoothstep(.079,.15+footprint,abs(ramp-.74));
                half stripe=smoothstep(.3,.54,frac(.74*(ramp+u)))*smoothstep(3.25,4,u)
                    *(1-smoothstep(5,8,ramp))*(1-smoothstep(9.5,11,u))
                    *smoothstep(-2.7,-1.3,road)*(1-smoothstep(-.94,-.65,road));
                half wear=saturate(.38+ink*2.87+stone.r*.42)*saturate(.153/footprint);
                pavement+=half3(.176,.186,.173)*max(V,paint)*wear+half3(.242,.13,.035)*stripe*wear;
            }
            pavement*=1-.18*smoothstep(.36,.71,detail.r);
            colour=lerp(colour,pavement,paved);
            smooth=lerp(smooth,.34+.089*stain,paved);
            relief=lerp(relief,.236,paved);
            float2 yardRel=p*(p.x>0?-1:1)-float2(-71.5,-33);
            float2 rack=mul(float2x2(.927,-.375,.375,.927),yardRel);
            float2 edgeRack=abs(rack)-float2(5.9,2.75);
            float apron=max(edgeRack.x,edgeRack.y);
            half rackBase=1-smoothstep(-.08,.26,apron+ink*.5);
            half marking=1-smoothstep(.03,.105+footprint,abs(apron+.33));
            half3 cargo=half3(.092,.088,.077)*(.48+grain*.85+stone.a*.35);
            cargo+=half3(.2,.145,.058)*marking*smoothstep(.27,.68,grain);
            colour=lerp(colour,cargo,rackBase*(1-_Reach));
            // The two dry docks use a separate expansion-joint pattern.
            float2 base=abs(p*(p.x>0?1:-1)-float2(93,3))-float2(13.4,17.4);
            if(_Reach>.5){
                float2 a=abs(p-_Ports.xy),b=abs(p-_Ports.zw);
                base=(max(a.x,a.y)<max(b.x,b.y)?a:b)-float2(12.8,12.8);
            }
            float yard=(1-smoothstep(-1.1,.48,max(base.x,base.y)+ink*2.24+stone.r*2.2-1.1))*(1-paved*.65);
            float2 tile=abs(frac((p+.31)*.211)-.5);
            half seam=1-smoothstep(.002,.011+footprint*.11,min(tile.x,tile.y));
            half wear=saturate(.21+.6*stone.r+.53*grain+.38*detail.r-.37*seam-.37*stone.b);
            float2 edge=abs(base+.43);
            half hatch=(1-smoothstep(.046,.13+footprint,min(edge.x,edge.y)))*step(.41,frac((p.x+p.y)*.74));
            half3 concrete=half3(.066,.071,.075)*wear+hatch*half3(.125,.09,.042)*grain;
            if(_Reach>.5)yard*=smoothstep(1.6,5.1,bank)*(1-bog)*(1-smoothstep(.29,1.1,i.world.y));
            colour=lerp(colour,concrete,yard);
            relief*=1-.56*yard;
            half3 n=normalize(i.normal+half3(bump.x*relief,0,bump.y*relief));
            half slope=saturate((1-i.normal.y)*23);
            half high=smoothstep(.24,1.87,i.world.y);
            half ridge=high*(1-paved)*saturate(stone.a*.27+stone.r);
            colour=lerp(colour,half3(.116,.134,.067)*(.51+.94*grain),ridge*.79);
            colour=lerp(colour,half3(.093,.085,.074)*(.32+.66*stone.a+.4*detail.r),slope*(1-paved)*.79);
            colour*=1-slope*.29;
            if(bank<3.2&&_SeaState>.5){
                // Tileable slopes and crest curvature, with deep and capillary
                // waves travelling in different directions. No atlas crops.
                float t=_Time.y;
                float2 wind=mul(float2x2(.911,-.412,.412,.911),p);
                half4 broad=SAMPLE_TEXTURE2D(_Swell,sampler_Swell,(wind+float2(.09,-.65)*t)*.0241)-.5h;
                float2 crossWind=mul(float2x2(.864,.503,-.503,.864),p);
                half4 fine=SAMPLE_TEXTURE2D(_Swell,sampler_Swell,(crossWind+float2(-.16,.33)*t)*.0611+.017*broad.rb)-.5h;
                half pulse=.72h*broad.b+.37h*fine.b;
                half2 slopeA=half2(.911h*broad.r+.412h*broad.g,-.412h*broad.r+.911h*broad.g);
                half2 slopeB=half2(.864h*fine.r-.503h*fine.g,.503h*fine.r+.864h*fine.g);
                half2 swash=slopeA*.71h+slopeB*.37h;
                float tide=.163*sin(t*1.32+dot(p,float2(.41,.18)));
                half limit=-bank+ink*.8h+(detail.r-.5h)*1.28h+(stone.a-.5h)*.44h+pulse*1.24h+tide;
                half flooded=smoothstep(-.16h,.44h,limit);
                half depth=smoothstep(.09h,9.45h,limit+1.18h*(detail.r-.5h)+.56h*ink)*(1-path.a*.63h);
                half3 ocean=lerp(half3(.013,.123,.118),half3(.0049,.026,.050),pow(saturate(depth),.61h));
                half glint=smoothstep(.139h,.405h,swash.y-.47h*swash.x+pulse*.12h);
                ocean+=half3(.081,.117,.128)*glint*glint;
                ocean+=half3(.021,.052,.067)*max(.0h,broad.b+fine.b*.46h);
                ocean*=.95h+.34h*pulse+.21h*swash.x+.29h*(detail.r-.5h);
                half shoal=path.a*(.34h+smoothstep(.23h,.77h,stone.r+ink*.36h+pulse*.27h)*.56h);
                ocean=lerp(ocean,half3(.087,.132,.108)*(.31h+grain*.6h+detail.a*.63h),shoal);
                half surfLine=abs(limit+.8h*pulse-.15h);
                half fringe=(1-smoothstep(.024h,.71h,surfLine))*(.2h+.57h*grain);
                half breaker=smoothstep(.28h,.68h,broad.a+fine.a*.48h+pulse*.73h);
                half white=fringe*smoothstep(.24h,.52h,stone.r+.26h*ink+.39h*fine.a)+
                    breaker*(.073h+.53h*(1-depth)+.26h*path.a)*flooded;
                half3 sand=half3(.124,.109,.076)*(.3h+.95h*grain+.33h*stone.a);
                colour=lerp(colour,sand,(1-smoothstep(.34h,2.67h,bank-ink*1.81h-(detail.g-.5h)*1.27h))*(1-paved*.74h));
                colour=lerp(colour,ocean,flooded);
                colour=lerp(colour,half3(.42,.53,.55),saturate(white));
                n=normalize(lerp(n,half3(.61h*swash.x,1,.64h*swash.y),flooded));
                smooth=lerp(smooth,.68h+.091h*swash.y-white*.38h,flooded);
            }else if(bank<3.2){
                float t=_Time.y;
                float side=p.x<0?-1:1;
                float station=p.y*side;
                float channel=min(abs(station-25),abs(station+26));
                float shallow=(1-smoothstep(2.41,7.24,channel+ink*2.3+(stone.r-.5)*2.8+(detail.r-.5)*2.2))*(1-smoothstep(44,50,abs(p.x)));
                if(_Reach>.5)shallow=path.a;
                float2 a=p*float2(.026,.015)+float2(-.007,.023)*t;
                float2 b=mul(float2x2(.76,-.65,.65,.76),p)*float2(.035,.075)+float2(-.017,-.032)*t;
                half2 ripple=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,abs(frac(a)*2-1)*.15+.245)).xy;
                half2 foamMap=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,abs(frac(b)*2-1)*.12+.28)).xy;
                float lift=.14*sin(p.y*2.4+p.x*.63+t*1.78)+.13*cos(p.x*.37-p.y*1.42+t*1.41);
                float chop=.49*ripple.y+.26*foamMap.x+lift;
                float limit=-bank+ink*1.08+chop*.94+(detail.r-.5)*1.53+(stone.a-.5)*.44;
                half water=smoothstep(-.18,.42,limit);
                half depth=saturate(.133*limit+.07*grove+.16*(detail.r-.5))*(1-shallow*.61);
                half3 sea=lerp(half3(.012,.118,.114),half3(.006,.033,.058),depth);
                half glint=smoothstep(.13,.91,ripple.y+foamMap.y*.376+chop*.312);
                sea+=half3(.061,.101,.129)*glint*glint;
                half sandbar=smoothstep(.18,.79,stone.r+chop*.27+ink*.35);
                half3 pebbles=half3(.092,.125,.093)*(.3+grain*.6+detail.a*.66);
                sea=lerp(sea,pebbles,shallow*(.28+.62*sandbar));
                half white=(1-smoothstep( .039,.67,abs(limit)))*(.22+.51*grain)*smoothstep(.19,.59,stone.r+.1);
                white+=smoothstep(.5,1.1,foamMap.y+ripple.y)*(.3+1.07*shallow)*water;
                white+=shallow*.29*smoothstep(.37,.74,ripple.x+.3*foamMap.y+chop*.53)*water;
                half3 strand=half3(.128,.108,.071)*(.29+.95*grain+.33*stone.a);
                colour=lerp(colour,strand,(1-smoothstep(.34,2.87,bank-ink*2.12-(detail.g-.5)*1.45))*(1-paved*.74));
                colour=lerp(colour,sea*(.91+.38*chop),water);
                colour=lerp(colour,half3(.401,.49,.48),saturate(white));
                n=normalize(lerp(n,half3(.29*ripple.x+.059*foamMap.x,1,chop*.47),water));
                smooth=lerp(smooth,.645+ripple.y*.061,water);
            }
            InputData data=(InputData)0;
            data.positionWS=i.world;data.normalWS=n;
            data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
            data.shadowCoord=TransformWorldToShadowCoord(i.world,false);
            data.bakedGI=EvaluateAmbientProbe(n);
            data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
            data.shadowMask=1;data.preExposureMultiplier=GetPreExposureMultiplier();
            SurfaceData surf=(SurfaceData)0;
            surf.albedo=colour;surf.smoothness=smooth;surf.alpha=1;surf.occlusion=1;
            surf.normalTS=half3(0,0,1);
            URP_LIGHT_ACCUM4 lit=UniversalFragmentPBR(data,surf,false,true,false,false,true,false,true);
            return half4(ClampExposed(data.preExposureMultiplier*BlendDistanceFog(lit.rgb,i.pos)),1);
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
