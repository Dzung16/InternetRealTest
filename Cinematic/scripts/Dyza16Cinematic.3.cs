using System;
using System.Diagnostics;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

// DYZA16 Cinematic Camera 1.0 -- SHVDN 3, no external menu dependency.
public sealed class Dyza16Cinematic : Script
{
    enum View { Stock, ChaseClose, ChaseFar, Cockpit, Hood, Bumper, RearLow, FrontLow, LeftRolling, RightRolling, HighFollow, Wheel, Orbit, Auto }
    static readonly string[] Names = { "ORIGINAL", "CLOSE CHASE", "FAR CHASE", "COCKPIT", "HOOD", "BUMPER", "REAR LOW", "FRONT LOW", "LEFT ROLLING", "RIGHT ROLLING", "HIGH FOLLOW", "WHEEL DETAIL", "360 SHOWCASE", "AUTO CINEMATIC" };
    static readonly View[] Shots = { View.RearLow, View.LeftRolling, View.FrontLow, View.RightRolling, View.HighFollow, View.Wheel, View.ChaseFar };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Keys nextKey, cinemaKey, orbitKey, resetKey, hudKey;
    readonly bool replaceButton, collision, fade, label, autoBars;
    readonly int nextControl, cinematicControl, shotMs, switchMs, holdMs;
    long nextPressedAt, cinemaPressedAt;
    bool nextArmed, cinemaArmed;
    readonly float smoothing, fovBoost, orbitRate;
    bool hideHud, faulted, savedModeValid, initialized, previousNext, previousCinema;
    int vehicle, savedMode, cam, ray, rayGeneration, generation, shotIndex;
    long lastTime, switchAt, showUntil, shotAt, lastInput = -1000;
    View selected = View.Stock, current = View.Stock, target = View.Stock;
    bool switching;
    Vector3 position, look, min, max, lastVehiclePosition;
    float fov, roll, orbitAngle, safeFraction = 1f;
    Vector3 rayStart, rayEnd;
    bool previousCockpit;

    public Dyza16Cinematic()
    {
        var s = ScriptSettings.Load("scripts\\Dyza16Cinematic.ini");
        nextKey = Key(s, "NextView", Keys.F6); cinemaKey = Key(s,"Cinematic",Keys.F7);
        holdMs = ClampInt(s.GetValue("Controls","HoldMilliseconds",650),350,1500);
        orbitKey = Key(s,"Showcase",Keys.F8); resetKey = Key(s,"Reset",Keys.F9); hudKey = Key(s,"ToggleHUD",Keys.F10);
        replaceButton = s.GetValue("Controls","ReplaceNativeCamera",true);
        nextControl = ClampInt(s.GetValue("Controls","NextControl",0),0,360);
        cinematicControl = ClampInt(s.GetValue("Controls","CinematicControl",80),0,360);
        shotMs = ClampInt(s.GetValue("Cinematic","ShotMilliseconds",5500),1800,20000);
        switchMs = ClampInt(s.GetValue("Camera","SwitchMilliseconds",420),120,1000);
        smoothing = Clamp(s.GetValue("Camera","Smoothing",8f),2f,25f);
        fovBoost = Clamp(s.GetValue("Camera","SpeedFovBoost",12f),0f,25f);
        orbitRate = Clamp(s.GetValue("Cinematic","OrbitDegreesPerSecond",13f),2f,45f);
        collision = s.GetValue("Camera","Collision",true); fade = s.GetValue("Camera","FadeTransition",true);
        label = s.GetValue("HUD","CameraLabel",true); autoBars = s.GetValue("HUD","Letterbox",true);
        hideHud = s.GetValue("HUD","HideInCinematic",true);
        Interval = 0;
        Tick += OnTick; KeyDown += OnKey; Aborted += delegate { SafeReset(); };
    }
    static Keys Key(ScriptSettings s, string n, Keys fallback) { Keys k; return Enum.TryParse(s.GetValue("Controls",n,fallback.ToString()),true,out k) ? k : fallback; }
    static float Clamp(float x,float a,float b) { return Math.Max(a,Math.Min(b,x)); }
    static int ClampInt(int x,int a,int b) { return Math.Max(a,Math.Min(b,x)); }
    static float Len(Vector3 v) { return (float)Math.Sqrt(v.X*v.X+v.Y*v.Y+v.Z*v.Z); }
    static Vector3 Unit(Vector3 v) { float l=Len(v); return l<0.0001f ? new Vector3(0,1,0) : v*(1f/l); }
    static Vector3 Mix(Vector3 a,Vector3 b,float t) { return a+(b-a)*t; }
    static float Mix(float a,float b,float t) { return a+(b-a)*t; }
    static float Rad(float degrees) { return degrees*(float)Math.PI/180f; }
    static float Deg(double radians) { return (float)(radians*180.0/Math.PI); }
    static bool IsCinema(View v) { return (int)v>=(int)View.RearLow; }
    long Now { get { return clock.ElapsedMilliseconds; } }
    void OnKey(object sender,KeyEventArgs e)
    {
        if (faulted || vehicle==0 || Now-lastInput<180) return;
        if(e.KeyCode==nextKey) Next();
        else if(e.KeyCode==cinemaKey) Select(selected==View.Auto?View.Stock:View.Auto);
        else if(e.KeyCode==orbitKey) Select(selected==View.Orbit?View.Stock:View.Orbit);
        else if(e.KeyCode==resetKey) { SafeReset(); lastInput=Now; }
        else if(e.KeyCode==hudKey) { hideHud=!hideHud; lastInput=Now; }
    }
    void Next() { Select((int)selected >= (int)View.Bumper ? View.Stock : (View)((int)selected+1)); }
    void Select(View v)
    {
        if (vehicle==0) return;
        lastInput=Now; selected=v; showUntil=Now+1900;
        if(v==View.Auto) { shotIndex=0; shotAt=Now; Begin(Shots[0]); }
        else Begin(v);
    }
    void Begin(View v)
    {
        target=v; switchAt=Now; switching=true;
        if(!fade) Commit();
    }
    void Commit()
    {
        current=target; generation++; safeFraction=1; initialized=false;
        if(current==View.Stock || current==View.Cockpit)
        {
            ReleaseCamera();
            if(savedModeValid) Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE,current==View.Cockpit?4:savedMode);
            previousCockpit=current==View.Cockpit;
        }
        else
        {
            if(previousCockpit && savedModeValid) Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE,savedMode);
            previousCockpit=false;
        }
        if(!fade) switching=false;
    }
    void OnTick(object sender,EventArgs e)
    {
        if(faulted) return;
        try { Update(); }
        catch(Exception ex)
        {
            SafeReset(); faulted=true;
            try { System.IO.File.AppendAllText("scripts\\Dyza16Cinematic.error.log",DateTime.UtcNow+" "+ex+Environment.NewLine); } catch { }
        }
    }
    void Update()
    {
        long now=Now; float dt=Clamp((now-lastTime)/1000f,0.001f,0.1f); lastTime=now;
        Ped p=Game.Player.Character;
        if(p==null || !p.Exists() || p.IsDead || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE)) { SafeReset(); return; }
        Vehicle v=p.CurrentVehicle;
        if(v==null || !v.Exists() || !Function.Call<bool>(Hash.IS_PED_IN_ANY_VEHICLE,p.Handle,false)) { SafeReset(); return; }
        if(vehicle!=v.Handle)
        {
            SafeReset(); vehicle=v.Handle;
            savedMode=Function.Call<int>(Hash.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE); savedModeValid=true;
            using(var lo=new OutputArgument()) using(var hi=new OutputArgument())
            {
                Function.Call(Hash.GET_MODEL_DIMENSIONS,v.Model.Hash,lo,hi);
                min=lo.GetResult<Vector3>(); max=hi.GetResult<Vector3>();
            }
            if(max.Y-min.Y<0.5f || max.Z-min.Z<0.3f) { min=new Vector3(-0.8f,-2f,-0.5f); max=new Vector3(0.8f,2f,1f); }
        }
        if(replaceButton)
        {
            Function.Call(Hash.DISABLE_CONTROL_ACTION,0,nextControl,true);
            Function.Call(Hash.DISABLE_CONTROL_ACTION,0,cinematicControl,true);
            bool n=Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,nextControl);
            bool c=Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,cinematicControl);
            if(n && !previousNext) { nextPressedAt=now; nextArmed=true; }
            if(c && !previousCinema) { cinemaPressedAt=now; cinemaArmed=true; }
            if(!n && previousNext && nextArmed) {
                nextArmed=false;
                if(now-lastInput>=180) { if(now-nextPressedAt>=holdMs) Select(View.Stock); else Next(); }
            }
            if(!c && previousCinema && cinemaArmed) {
                cinemaArmed=false;
                if(now-lastInput>=180) {
                    if(now-cinemaPressedAt>=holdMs) Select(selected==View.Orbit?View.Stock:View.Orbit);
                    else Select(IsCinema(selected)?View.Stock:View.Auto);
                }
            }
            previousNext=n; previousCinema=c;
        }
        if(selected==View.Auto && !switching && now-shotAt>=shotMs)
        { shotIndex=(shotIndex+1)%Shots.Length; shotAt=now; Begin(Shots[shotIndex]); }
        float opacity=0;
        if(switching)
        {
            long age=now-switchAt; float t=Clamp(age/(float)switchMs,0,1);
            if(t>=0.5f && current!=target) Commit();
            opacity=1f-Math.Abs(2f*t-1f);
            if(t>=1) { switching=false; opacity=0; }
        }
        if(current!=View.Stock && current!=View.Cockpit) Render(v,dt);
        else DrainRay();
        bool clean=IsCinema(current) && hideHud;
        if(clean) Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
        if(IsCinema(current)&&autoBars) { Rect(.5f,.036f,1f,.072f,0,0,0,255); Rect(.5f,.964f,1f,.072f,0,0,0,255); }
        if(label&&now<showUntil) DrawLabel(now);
        if(opacity>0) Rect(.5f,.5f,1f,1f,0,0,0,(int)(opacity*255f));
    }
    void Render(Vehicle v,float dt)
    {
        float speed=Clamp(v.Speed,0,100), fast=Clamp(speed/65f,0,1);
        float w=Clamp(Math.Max(Math.Abs(min.X),Math.Abs(max.X)),0.3f,3f);
        float front=Clamp(max.Y,0.4f,8f), rear=Clamp(-min.Y,0.4f,8f), top=Clamp(max.Z,0.25f,4f);
        float low=min.Z+0.35f, center=(max.Z+min.Z)*.5f;
        // Local GTA coordinates: X right, Y forward, Z up.
        Vector3 a,b; float lens=55f, desiredRoll=0f;
        bool outside=true;
        switch(current)
        {
            case View.ChaseClose: a=new Vector3(0,-rear-2.1f-fast*.7f,top+.65f); b=new Vector3(0,front*.35f,center+.45f); lens=59; break;
            case View.ChaseFar: a=new Vector3(0,-rear-4.8f-fast*1.3f,top+1.65f); b=new Vector3(0,front*.5f,center+.2f); lens=64; break;
            case View.Hood: a=new Vector3(0,front*.56f,top*.75f+.12f); b=a+new Vector3(0,35f,-.25f); lens=67; outside=false; break;
            case View.Bumper: a=new Vector3(0,front+.18f,low+.3f); b=a+new Vector3(0,35f,.5f); lens=72; outside=false; break;
            case View.RearLow: a=new Vector3(w*.55f,-rear-2.6f,low+.18f); b=new Vector3(0,.1f,center+.15f); lens=47; break;
            case View.FrontLow: a=new Vector3(-w*.65f,front+3.1f,low+.25f); b=new Vector3(0,0,center+.15f); lens=48; break;
            case View.LeftRolling: a=new Vector3(-w-3f,front*.2f,low+.4f); b=new Vector3(0,0,center+.1f); lens=50; break;
            case View.RightRolling: a=new Vector3(w+3f,-rear*.25f,low+.4f); b=new Vector3(0,0,center+.1f); lens=50; break;
            case View.HighFollow: a=new Vector3(-w*1.6f,-rear-4f,top+3.5f); b=new Vector3(0,front*.5f,center); lens=55; break;
            case View.Wheel: a=new Vector3(w+1.35f,front*.65f,low+.08f); b=new Vector3(w*.65f,front*.3f,low+.22f); lens=62; break;
            default:
                orbitAngle=(orbitAngle+orbitRate*dt)%360f;
                float r=Math.Max(front+rear,2f)*.68f+2.25f;
                a=new Vector3((float)Math.Sin(Rad(orbitAngle))*r,(float)Math.Cos(Rad(orbitAngle))*r,top+.25f+(float)Math.Sin(Rad(orbitAngle*.5f))*.65f);
                b=new Vector3(0,0,center+.1f); lens=47; break;
        }
        Vector3 desired=Offset(v,a), aim=Offset(v,b);
        Vector3 basePosition=v.Position;
        if(initialized)
        {
            Vector3 movement=basePosition-lastVehiclePosition;
            if(Len(movement)<25f) { position+=movement; look+=movement; }
            else initialized=false;
        }
        lastVehiclePosition=basePosition;
        // External cameras use world-up horizon and velocity-dependent follow lag.
        lens+=fast*fovBoost*(outside?.8f:1f);
        float gain=1f-(float)Math.Exp(-smoothing*dt*(outside?1f:2.5f));
        Vector3 anchor=Offset(v,new Vector3(0,0,top+.12f));
        DrainRay();
        if(collision && outside)
        {
            safeFraction=Clamp(safeFraction,0.12f,1f);
            if(ray==0)
            {
                rayStart=anchor; rayEnd=desired; rayGeneration=generation;
                ray=Function.Call<int>((Hash)0x28579D1B8F8AAC80UL,anchor.X,anchor.Y,anchor.Z,desired.X,desired.Y,desired.Z,.23f,19,v.Handle,7);
            }
            desired=Mix(anchor,desired,safeFraction);
        }
        if(!initialized || Len(desired-position)>25f)
        { position=desired; look=aim; fov=lens; roll=desiredRoll; initialized=true; }
        else
        {
            position=Mix(position,desired,gain); look=Mix(look,aim,gain); fov=Mix(fov,lens,gain); roll=Mix(roll,desiredRoll,gain);
            if(outside && safeFraction<.99f) position=desired;
        }
        Vector3 d=look-position;
        float pitch=Deg(Math.Atan2(d.Z,Math.Sqrt(d.X*d.X+d.Y*d.Y)));
        float yaw=Deg(Math.Atan2(-d.X,d.Y));
        bool create=cam==0;
        if(create) cam=Function.Call<int>(Hash.CREATE_CAM,"DEFAULT_SCRIPTED_CAMERA",true);
        if(cam==0) throw new InvalidOperationException("CREATE_CAM failed");
        Function.Call(Hash.SET_CAM_COORD,cam,position.X,position.Y,position.Z);
        Function.Call(Hash.SET_CAM_ROT,cam,pitch,roll,yaw,2);
        Function.Call(Hash.SET_CAM_FOV,cam,fov);
        if(create) { Function.Call(Hash.SET_CAM_ACTIVE,cam,true); Function.Call(Hash.RENDER_SCRIPT_CAMS,true,false,0,true,false); }
    }
    void DrainRay()
    {
        if(ray==0) return;
        using(var hit=new OutputArgument()) using(var point=new OutputArgument()) using(var normal=new OutputArgument()) using(var entity=new OutputArgument())
        {
            int status=Function.Call<int>((Hash)0x3D87450E15D98694UL,ray,hit,point,normal,entity);
            if(status==1) return;
            ray=0;
            if(status!=2 || rayGeneration!=generation) return;
            if(hit.GetResult<bool>())
            {
                float length=Len(rayEnd-rayStart);
                safeFraction=Clamp((Len(point.GetResult<Vector3>()-rayStart)-.30f)/Math.Max(.1f,length),.12f,1f);
            }
            else safeFraction=Mix(safeFraction,1f,.35f);
        }
    }
    static Vector3 Offset(Vehicle v,Vector3 p) { return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS,v.Handle,p.X,p.Y,p.Z); }
    void ReleaseCamera()
    {
        if(cam==0) return;
        int handle=cam; cam=0;
        try { Function.Call(Hash.RENDER_SCRIPT_CAMS,false,false,0,true,false); } finally { Function.Call(Hash.DESTROY_CAM,handle,false); }
    }
    void SafeReset()
    {
        try { ReleaseCamera(); } catch { }
        if(savedModeValid && (previousCockpit || current!=View.Stock)) { try { Function.Call(Hash.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE,savedMode); } catch { } }
        selected=current=target=View.Stock; switching=false; initialized=false; previousCockpit=false;
        savedModeValid=false; vehicle=0; generation++; showUntil=0; previousNext=previousCinema=false; nextArmed=cinemaArmed=false;
        safeFraction=1f;
        try { DrainRay(); } catch { ray=0; }
    }
    static void Rect(float x,float y,float width,float height,int r,int g,int b,int alpha) { Function.Call(Hash.DRAW_RECT,x,y,width,height,r,g,b,ClampInt(alpha,0,255)); }
    static void Text(string str,float x,float y,float scale,int r,int g,int b,int alpha)
    {
        Function.Call(Hash.SET_TEXT_FONT,0); Function.Call(Hash.SET_TEXT_SCALE,scale,scale);
        Function.Call(Hash.SET_TEXT_COLOUR,r,g,b,alpha); Function.Call(Hash.SET_TEXT_CENTRE,true);
        Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
        Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,str);
        Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT,x,y,0);
    }
    void DrawLabel(long now)
    {
        int alpha=(int)(255*Clamp((showUntil-now)/350f,0,1));
        Rect(.5f,.145f,.24f,.085f,10,12,15,(int)(alpha*.80f));
        Rect(.5f,.105f,.24f,.003f,155,120,255,alpha);
        Text("DYZA16  /  CAMERA SYSTEM",.5f,.112f,.27f,180,175,205,alpha);
        Text(Names[(int)selected],.5f,.137f,.42f,255,255,255,alpha);
        for(int i=0;i<Names.Length;i++) Rect(.5f+(i-6.5f)*.014f,.177f,.010f,.004f,i==(int)selected?160:85,i==(int)selected?115:85,i==(int)selected?255:90,alpha);
    }
}