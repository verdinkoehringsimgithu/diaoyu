// Spring.png is a painted panorama with its waterline at row 737 of 887.
// The sky and its reflection use the same projection, wind and cloud phase.
float4 _QLScenicView;   // cast yaw, horizontal and vertical scale, eye view
float4 _QLScenicMotion; // cloud phase, depth, wind, idle movement
float4 _QLScenicOffset; // camera displacement relative to the overview, horizon angle

float SpringFold(float u) { return 1.0-abs(frac(.5*u)*2.0-1.0); }

float2 DayView(float3 ray, float shift, float reflected)
{
    float wide = step(1.0,_ScreenParams.x/_ScreenParams.y);
    float live = step(.01,_QLScenicView.y);
    float2 scale = lerp(lerp(float2(1.27324,2.22),float2(.63662,2.58),wide),
                        _QLScenicView.yz,live);
    float rim = lerp(lerp(.017,.011,wide),_QLScenicOffset.w,live);
    float yaw = atan2(ray.x,ray.z)-_QLScenicView.x;
    float pitch = atan2(ray.y,max(.001,length(ray.xz)));
    // Reflect around the apparent far bank, not the centre of the screen.
    float v = .169 + (pitch+rim)*(1-2*reflected)*scale.y;
    float x = yaw*scale.x + shift + .026*_QLScenicView.w;
    // Ease the last few degrees of wide / off-axis shots into the painted margins.
    float excess = max(abs(x)-.414,0.0);
    x = sign(x)*(min(abs(x),.414)+.085*excess/(.085+excess));
    return float2(.5+x,v);
}

float SpringPatch(float2 p, float2 centre, float2 radius)
{
    float2 q=(p-centre)/radius;
    return 1-smoothstep(.36,1.0,dot(q,q));
}

float2 SpringDepthUV(float2 uv)
{
    // Near banks frame the receding V of the valley. The pavilion and trees
    // share a broad depth plateau so its roof and pillars stay rigid.
    float bank = smoothstep(.075,.29,abs(uv.x-.55));
    float nearLayer = 1-smoothstep(.23+.18*bank,.40+.18*bank,uv.y);
    float rangeLayer = 1-smoothstep(.42,.64,uv.y);
    float depth = .21*rangeLayer + .79*nearLayer;
    float2 travel = float2(.003*_QLScenicOffset.x + _QLScenicMotion.w,
                           .003*_QLScenicOffset.y);
    travel -= (uv-float2(.5,.169)) * (.005*_QLScenicOffset.z);
    travel.y *= smoothstep(.17,.36,uv.y);
    uv += travel*depth*_QLScenicMotion.y;
    return float2(SpringFold(uv.x),uv.y);
}

half3 SpringLandscape(sampler2D pano, float2 projected)
{
    float t = _Time.y;
    // Above the highest ridge (including the sky reflected in near water),
    // no foliage, waterfall or depth calculations are needed.
    float2 cloudUV = float2(SpringFold(projected.x-_QLScenicMotion.x),.665+.33*saturate((projected.y-.50)*2));
    half3 sky = tex2D(pano,cloudUV).rgb;
    sky = lerp(half3(.76,.91,1),sky,smoothstep(.46,.69,projected.y));
    sky = lerp(sky,half3(.19,.53,.94),smoothstep(.96,1.18,projected.y));
    float2 dx = ddx(projected), dy = ddy(projected);
    UNITY_BRANCH if (projected.y >= .68) return sky;
    float2 uv = SpringDepthUV(projected);
    // Willow tips bend in gusts. Leave the trunk, pavilion roof and stones still.
    float willow = SpringPatch(uv,float2(.135,.408),float2(.083,.126))
                 + SpringPatch(uv,float2(.322,.292),float2(.041,.099));
    float roof = smoothstep(.135,.159,uv.x)*(1-smoothstep(.266,.294,uv.x))*(1-smoothstep(.32,.423,uv.y));
    float gust = sin(1.73*t+uv.y*12+uv.x*33)+.38*sin(3.1*t+uv.x*105);
    uv.x += .0027*gust*willow*(1-roof)*_QLScenicMotion.z;

    float2 sampleUV = clamp(uv,.002,.998);
    half3 c = tex2Dgrad(pano,sampleUV,dx,dy).rgb;
    // The top strip contains only cloud and sky. Move it behind the original
    // mountain silhouette, leaving a pale band of atmosphere on the horizon.
    float valley = 1-smoothstep(.105,.32,abs(uv.x-.54));
    float skyMask = smoothstep(.448,.52,uv.y)*smoothstep(.77,.96,c.b)
                  * smoothstep(.37+.16*valley,.58+.11*valley,c.r);
    skyMask = max(skyMask,smoothstep(.65,.68,uv.y));
    c = lerp(c,sky,skyMask);

    // Two soft banks of mist drift between ridges. Moving cloud shadows
    // modulate the sunlit hills without shifting their silhouettes.
    float phase = _QLScenicMotion.x*3.14159265;
    float veil = sin(uv.x*23-phase*5)+.42*sin(uv.x*52+phase*3);
    float mistY = .373 + .021*veil + .08*abs(uv.x-.54);
    float mist = 1-smoothstep(.005,.068,abs(uv.y-mistY));
    float light = sin(uv.x*12+uv.y*5-phase*4)+.45*sin(uv.x*26-phase*7);
    float land = (1-skyMask)*smoothstep(.17,.24,uv.y);
    c *= 1 + land*(.038*light-.018);
    c = lerp(c,half3(.81,.92,.99),land*valley*(.055+.135*mist)*smoothstep(.25,.36,uv.y));

    // Blue-white water only, bounded away from the adjacent rock and trees.
    float2 cascade = float2(uv.x-.79-(uv.y-.25)*.24,uv.y-.25);
    float falls = SpringPatch(cascade,float2(0,0),float2(.042,.094))*smoothstep(.46,.85,c.b);
    float stream = cascade.x*415;
    float run = uv.y*178+t*11+sin(stream)*2.7;
    c += falls*(.094*sin(run)+.055*sin(run*1.71+stream));
    float spray = SpringPatch(uv,float2(.774,.183),float2(.052,.023));
    c = lerp(c,half3(.93,.99,1),spray*(.22+.09*sin(t*3.4+uv.x*85)));
    return c;
}
