using UnityEngine;
namespace Alterverse.Visuals
{
public sealed class RealityCoreShell:MonoBehaviour
{
Transform root;Material metal,secondary,energy;
Alterverse.Combat.Health health;Alterverse.Combat.RealityCore core;Color energyColor;float hitUntil;
bool collapsing;float collapseStartedAt;int collapseStage;Color collapseWinnerColor,collapseFireColor;
ChronoRingMotion[] chronoRings;

public static void TriggerMatchFinale(int winningTeam)
{
    int losingTeam=winningTeam==0?1:0;
    RealityCoreShell targetShell=null;
    foreach(RealityCoreShell shell in FindObjectsByType<RealityCoreShell>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
    {
        if(shell==null)continue;
        int shellTeam=shell.core!=null?shell.core.Team:(shell.gameObject.name.Contains("Zero")?0:1);
        if(shellTeam==losingTeam){targetShell=shell;break;}
    }
    var frontVisual=FindAnyObjectByType<Alterverse.Match.DimensionsFrontVisual>();
    if(frontVisual!=null)frontVisual.TriggerFinaleSurge(winningTeam);
    if(targetShell!=null)targetShell.BeginCollapse(winningTeam);
    else
    {
        Vector3 fallbackPos=new Vector3(losingTeam==0?-36f:36f,0f,0f);
        var cam=UnityEngine.Camera.main?.GetComponent<Alterverse.CameraSystem.MobaCamera>();
        if(cam!=null){cam.BeginFinaleFocus(fallbackPos);cam.TriggerFinaleShake(.75f);}
        Color winColor=winningTeam==0?StylizedArtDirection.ZeroEnergy:StylizedArtDirection.LumenEnergy;
        Color fire=new Color(1f,.38f,.12f);
        BomberNukeVfx.TryPlay(fallbackPos+Vector3.up*.35f,12.5f);
        BomberExplosionVfx.Play(fallbackPos+Vector3.up*.45f,fire,12.5f);
        BomberExplosionVfx.Play(fallbackPos+Vector3.up*1.7f,winColor,10f);
    }
}

public void BeginCollapse(int winningTeam)
{
    if(collapsing)return;
    collapsing=true;
    collapseStartedAt=Time.unscaledTime;
    collapseStage=0;
    collapseWinnerColor=winningTeam==0?StylizedArtDirection.ZeroEnergy:StylizedArtDirection.LumenEnergy;
    collapseFireColor=Alterverse.Match.ArenaVariantRuntime.IsKryon?new Color(.72f,.97f,1f):
        Alterverse.Match.ArenaVariantRuntime.IsNoxara?new Color(1f,.74f,.04f):new Color(1f,.36f,.10f);
    chronoRings=GetComponentsInChildren<ChronoRingMotion>(true);
    for(int i=0;i<chronoRings.Length;i++)
        if(chronoRings[i]!=null)chronoRings[i].Configure((i%2==0?1:-1)*(160f+i*65f));
    var cam=UnityEngine.Camera.main?.GetComponent<Alterverse.CameraSystem.MobaCamera>();
    if(cam!=null)cam.BeginFinaleFocus(transform.position);
}

void Update()
{
    if(collapsing)
    {
        UpdateCollapse();
        return;
    }
    if(energy==null)return;
    bool vulnerable=core!=null&&core.IsVulnerable;
    float hit=Time.unscaledTime<hitUntil?1:0;
    Color color=Color.Lerp(energyColor,Color.white,hit*.82f);
    float pulse=vulnerable?1.55f+.22f*Mathf.Sin(Time.time*3.4f):.30f;
    energy.SetColor("_EmissionColor",color*pulse);
}

void UpdateCollapse()
{
    float elapsed=Mathf.Max(0f,Time.unscaledTime-collapseStartedAt);
    Vector3 pos=transform.position;
    var cam=UnityEngine.Camera.main?.GetComponent<Alterverse.CameraSystem.MobaCamera>();

    if(elapsed<1.46f&&root!=null)
    {
        float tremor=Mathf.Lerp(.04f,.22f,Mathf.Clamp01(elapsed/1.4f));
        root.localPosition=new Vector3(
            Mathf.Sin(Time.unscaledTime*68f)*tremor,
            Mathf.Cos(Time.unscaledTime*54f)*tremor*.4f,
            Mathf.Sin(Time.unscaledTime*79f+1.1f)*tremor);
    }

    if(energy!=null)
    {
        if(elapsed<1.46f)
        {
            float flash=.5f+.5f*Mathf.Sin(Time.unscaledTime*34f);
            Color overload=Color.Lerp(Color.Lerp(energyColor,collapseWinnerColor,flash),Color.white,.45f+.35f*flash);
            energy.SetColor("_EmissionColor",overload*(2.4f+elapsed*1.8f));
        }
        else
        {
            float ember=.12f+.08f*Mathf.Sin(Time.unscaledTime*11f);
            energy.SetColor("_EmissionColor",collapseFireColor*ember);
        }
    }

    if(collapseStage==0&&elapsed>=.22f)
    {
        collapseStage=1;
        BomberExplosionVfx.Play(pos+Vector3.up*1.65f,collapseWinnerColor,4.6f);
        if(cam!=null)cam.TriggerFinaleShake(.25f);
    }
    if(collapseStage==1&&elapsed>=.50f)
    {
        collapseStage=2;
        BomberExplosionVfx.Play(pos+new Vector3(.6f,1.4f,-.5f),collapseFireColor,5.4f);
        if(cam!=null)cam.TriggerFinaleShake(.35f);
    }
    if(collapseStage==2&&elapsed>=.78f)
    {
        collapseStage=3;
        Vector3 impact=pos+Vector3.up*.35f;
        BomberNukeVfx.TryPlay(impact,11.5f);
        BomberExplosionVfx.Play(impact,collapseFireColor,11.5f);
        BomberExplosionVfx.Play(pos+Vector3.up*1.75f,collapseWinnerColor,9.5f);
        Alterverse.Audio.DimensionAudio.PlayAt(Alterverse.Audio.DimensionSound.Explosion,impact,1f);
        if(cam!=null)cam.TriggerFinaleShake(.78f);
    }
    if(collapseStage==3&&elapsed>=1.12f)
    {
        collapseStage=4;
        Vector3 northFeed=pos+new Vector3(-1.9f,.32f,2.4f);
        Vector3 southFeed=pos+new Vector3(1.8f,.32f,-2.4f);
        BomberNukeVfx.TryPlay(northFeed,8.5f);
        BomberExplosionVfx.Play(northFeed,collapseFireColor,8.5f);
        BomberExplosionVfx.Play(southFeed,collapseWinnerColor,8.2f);
        Alterverse.Audio.DimensionAudio.PlayAt(Alterverse.Audio.DimensionSound.Explosion,northFeed,.9f);
        if(cam!=null)cam.TriggerFinaleShake(.62f);
    }
    if(collapseStage==4&&elapsed>=1.46f)
    {
        collapseStage=5;
        Vector3 coreBlast=pos+Vector3.up*.55f;
        BomberNukeVfx.TryPlay(coreBlast,14.5f);
        BomberExplosionVfx.Play(coreBlast,collapseFireColor,14.5f);
        BomberExplosionVfx.Play(pos+Vector3.up*2.1f,collapseWinnerColor,12f);
        Alterverse.Audio.DimensionAudio.PlayAt(Alterverse.Audio.DimensionSound.Explosion,coreBlast,1f);
        if(cam!=null)cam.TriggerFinaleShake(.98f);
        if(root!=null)
        {
            root.localPosition=new Vector3(0,-.38f,0);
            root.localRotation=Quaternion.Euler(14f,0f,-11f);
            root.localScale=new Vector3(1.16f,.72f,1.16f);
        }
        if(chronoRings!=null)
        {
            for(int i=0;i<chronoRings.Length;i++)
                if(chronoRings[i]!=null)chronoRings[i].Configure(0f);
        }
    }
}

void OnHit(float damage,float absorbed,GameObject source){if(damage>0)hitUntil=Time.unscaledTime+.18f;}
public void Build(bool zero){if(root!=null)return;EnsureSolidCollision();health=GetComponent<Alterverse.Combat.Health>();core=GetComponent<Alterverse.Combat.RealityCore>();if(health!=null)health.Damaged+=OnHit;root=new GameObject("DF_RealityCoreProduction").transform;root.SetParent(transform,false);root.localScale=Vector3.one*1.10f;Color e=zero?StylizedArtDirection.ZeroEnergy:StylizedArtDirection.LumenEnergy;energyColor=e;metal=Mat(Color.Lerp(StylizedArtDirection.Ink,zero?StylizedArtDirection.ZeroDark:StylizedArtDirection.LumenDark,.55f),.74f,.34f);secondary=Mat(Color.Lerp(Color.gray,zero?StylizedArtDirection.ZeroMid:StylizedArtDirection.LumenMid,.35f),.62f,.48f);energy=Mat(Color.Lerp(e,Color.white,.04f),.10f,.76f,true);StructureSurfaceMaterials.Apply(metal,StructureFinish.Metal);StructureSurfaceMaterials.Apply(secondary,StructureFinish.Deck);BuildBase();BuildFrame(zero);BuildChronosphere(zero);HorizontalRing("CoreHalo",1.42f,.035f,1.73f,energy);}
void EnsureSolidCollision()
{
    CapsuleCollider body=GetComponent<CapsuleCollider>()??gameObject.AddComponent<CapsuleCollider>();
    body.isTrigger=false;
    body.direction=1;
    body.radius=1.62f;
    body.height=3.40f;
    body.center=new Vector3(0,1.60f,0);
}
void BuildBase(){Disc("CoreLowerHousing",1.30f,.20f,.20f,metal);Disc("CoreUpperHousing",1.02f,.36f,.10f,secondary);Disc("CoreRecess",.70f,.425f,.025f,metal);HorizontalRing("CoreBaseEnergy",1.12f,.056f,.43f,energy);for(int i=0;i<6;i++){float a=i*Mathf.PI/3f;Vector3 from=new(Mathf.Cos(a)*.82f,.44f,Mathf.Sin(a)*.82f),to=new(Mathf.Cos(a)*1.20f,.25f,Mathf.Sin(a)*1.20f);Tube("PowerFeed",from,to,.070f,i%2==0?energy:secondary);}}
void BuildFrame(bool zero){for(int i=0;i<4;i++){float a=(i*90+45)*Mathf.Deg2Rad;Vector3 foot=new(Mathf.Cos(a)*1.18f,.48f,Mathf.Sin(a)*1.18f);Vector3 shoulder=new(Mathf.Cos(a)*.78f,1.65f,Mathf.Sin(a)*.78f);Tube("ChronoStrut",foot,shoulder,.105f,metal);Vector3 brace=new(Mathf.Cos(a)*.96f,1.18f,Mathf.Sin(a)*.96f);Tube("EnergyConduit",foot+Vector3.up*.08f,brace,.040f,energy);Node(shoulder,.15f,secondary);}}
void BuildChronosphere(bool zero){Vector3 center=new(0,1.72f,0);Node(center,.36f,energy);float[] radii={.72f,.96f,1.18f};Vector3[] rotations={new(68,0,0),new(18,34,58),new(42,72,18)};for(int i=0;i<3;i++){GameObject ring=ProductionMeshFactory.MeshObject("DF_ChronoRing_"+i,root,ProductionMeshFactory.Ring(radii[i],.052f,i==2?32:28,8),i==1?secondary:metal);ring.transform.localPosition=center;ring.transform.localRotation=Quaternion.Euler(rotations[i]);var motion=ring.AddComponent<ChronoRingMotion>();motion.Configure((i%2==0?1:-1)*(12f+i*7f));for(int j=0;j<4;j++){float a=j*Mathf.PI*.5f;Vector3 p=center+new Vector3(Mathf.Cos(a)*radii[i],0,Mathf.Sin(a)*radii[i]);Node(p,.062f,energy);}}for(int i=0;i<3;i++){float a=(i*120+(zero?18:0))*Mathf.Deg2Rad;Vector3 p=center+new Vector3(Mathf.Cos(a)*1.38f,.12f*Mathf.Sin(a*2),Mathf.Sin(a)*1.38f);Node(p,.11f,secondary);Tube("FieldArm",new Vector3(Mathf.Cos(a)*.8f,1.62f,Mathf.Sin(a)*.8f),p,.045f,secondary);}}
void HorizontalRing(string n,float radius,float width,float y,Material mat){GameObject g=ProductionMeshFactory.MeshObject("DF_"+n,root,ProductionMeshFactory.Ring(radius,width,32,8),mat);g.transform.localPosition=new Vector3(0,y,0);}
void Disc(string n,float radius,float y,float height,Material mat){GameObject g=ProductionMeshFactory.MeshObject("DF_"+n,root,ProductionMeshFactory.Disc(radius,height,32),mat);g.transform.localPosition=new Vector3(0,y,0);}
void Tube(string n,Vector3 a,Vector3 b,float r,Material mat){ProductionMeshFactory.MeshObject("DF_"+n,root,ProductionMeshFactory.Tube(a,b,r,8),mat);}
void Node(Vector3 p,float r,Material mat){GameObject g=ProductionMeshFactory.MeshObject("DF_CoreNode",root,ProductionMeshFactory.Ring(r*.62f,r*.28f,20,7),mat);g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(90,0,0);}
Material Mat(Color c,float metallic,float smooth,bool emissive=false){Shader sh=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");Material m=new(sh);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);m.color=c;if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);if(emissive){m.EnableKeyword("_EMISSION");if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",c*1.65f);}return m;}
void OnDestroy(){if(health!=null)health.Damaged-=OnHit;var owned=new System.Collections.Generic.HashSet<Mesh>();if(root!=null)foreach(MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh!=null&&owned.Add(filter.sharedMesh))Destroy(filter.sharedMesh);if(metal!=null)Destroy(metal);if(secondary!=null)Destroy(secondary);if(energy!=null)Destroy(energy);}

}
}

