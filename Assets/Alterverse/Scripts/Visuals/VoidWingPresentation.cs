using Alterverse.Characters;
using UnityEngine;
using UnityEngine.Rendering;
namespace Alterverse.Visuals
{
    // Cosmetic-only dimensional wings. No collider, light, particles or gameplay components.
    public sealed partial class VoidWingPresentation:MonoBehaviour
    {
        readonly Transform[] wings=new Transform[2];
        const float WingSize=.70f;
        Mesh mesh;Material core,edge,facet;Vector3 lastPosition;float motion,pulseUntil;bool preview,betaSupporter,plague,deluxe,demon;
        Color energyColor;

        public void Build(Transform visual,bool isPreview)
        {
            if(mesh!=null)return;preview=isPreview;betaSupporter=false;plague=false;deluxe=false;demon=false;angel=false;rgbRift=false;
            Shader coreShader=WingCoreShader(),edgeShader=WingEnergyShader();if(coreShader==null||edgeShader==null)return;
            core=CreateWingMaterial(coreShader,"DF_VoidObsidian",new Color(.055f,.028f,.105f));
            edge=CreateWingMaterial(edgeShader,"DF_VoidFractureEnergy",new Color(.56f,.16f,.94f));
            if(core.HasProperty("_Metallic"))core.SetFloat("_Metallic",.28f);
            if(core.HasProperty("_Smoothness"))core.SetFloat("_Smoothness",.68f);
            energyColor=new Color(.68f,.22f,1f);
            // Keep core emission subtle so the dark obsidian base color is never washed out by glow.
            EnableWingEmission(core,new Color(.24f,.07f,.52f)*.12f);
            EnableWingEmission(edge,energyColor*1.55f);
            var v=new System.Collections.Generic.List<Vector3>();var t=new System.Collections.Generic.List<int>();
            for(int blade=0;blade<3;blade++)
            {
                float y=.18f-blade*.29f,x=.24f+blade*.06f;
                int n=v.Count;v.Add(new Vector3(x,y,0));v.Add(new Vector3(.9f-blade*.12f,1.05f-blade*.4f,-.16f));v.Add(new Vector3(.70f-blade*.1f,.37f-blade*.3f,.02f));v.Add(new Vector3(x+.10f,y-.12f,.02f));
                t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            AddBackFaces(v,t);
            mesh=new Mesh{name="DF_VoidWingFractures"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            HeroId hero=GetComponent<HeroIdentity>() is HeroIdentity id?id.Hero:HeroId.Veyr;
            GetHeroWingMount(hero,.94f,out float scale,out float xSpread,out float height,out float zDepth);
            for(int side=0;side<2;side++)
            {
                var wing=new GameObject(side==0?"DF_VoidWingLeft":"DF_VoidWingRight");wing.transform.SetParent(visual,false);wings[side]=wing.transform;
                wing.transform.localPosition=new Vector3(side==0?-xSpread:xSpread,height,zDepth);
                wing.transform.localScale=new Vector3((side==0?-1:1)*scale,scale,scale);
                wing.AddComponent<MeshFilter>().sharedMesh=mesh;var r=wing.AddComponent<MeshRenderer>();r.sharedMaterial=core;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                AddEnergyEdges(wing.transform,v,3,.032f,"VoidEnergyEdge");
            }
            lastPosition=transform.position;
        }

        public void BuildBetaSupporter(Transform visual,bool isPreview,HeroId hero)
        {
            if(mesh!=null)return;preview=isPreview;betaSupporter=true;plague=false;deluxe=false;demon=false;angel=false;rgbRift=false;
            Shader coreShader=WingCoreShader(),edgeShader=WingEnergyShader();if(coreShader==null||edgeShader==null)return;
            core=CreateWingMaterial(coreShader,"DF_BetaSupporterWingCore",new Color(.11f,.018f,.026f));
            edge=CreateWingMaterial(edgeShader,"DF_BetaSupporterWingEnergy",new Color(.92f,.06f,.08f));
            if(core.HasProperty("_Metallic"))core.SetFloat("_Metallic",.38f);
            if(core.HasProperty("_Smoothness"))core.SetFloat("_Smoothness",.64f);
            energyColor=new Color(1f,.10f,.08f);
            // Restrained core emission preserves the dark obsidian-crimson blade body while edges glow crisp red.
            EnableWingEmission(core,new Color(.32f,.02f,.03f)*.12f);
            EnableWingEmission(edge,energyColor*1.65f);

            var v=new System.Collections.Generic.List<Vector3>();var t=new System.Collections.Generic.List<int>();
            for(int blade=0;blade<4;blade++)
            {
                float rootY=.34f-blade*.27f;
                float rootX=.18f+blade*.055f;
                float tipX=blade==0?1.46f:blade==1?1.72f:blade==2?1.62f:1.34f;
                float tipY=blade==0?1.52f:blade==1?.82f:blade==2?.10f:-.58f;
                float shoulderX=tipX-(blade<2?.34f:.28f);
                float shoulderY=tipY-(blade==0?.48f:.25f);
                int n=v.Count;
                v.Add(new Vector3(rootX,rootY,0));
                v.Add(new Vector3(tipX,tipY,-.13f));
                v.Add(new Vector3(shoulderX,shoulderY,.015f));
                v.Add(new Vector3(rootX+.12f,rootY-.17f,.02f));
                t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            AddBackFaces(v,t);
            mesh=new Mesh{name="DF_BetaSupporterWingBlades"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();

            GetHeroWingMount(hero,.96f,out float scale,out float xSpread,out float height,out float zDepth);
            for(int side=0;side<2;side++)
            {
                var wing=new GameObject(side==0?"DF_BetaSupporterWingLeft":"DF_BetaSupporterWingRight");wing.transform.SetParent(visual,false);wings[side]=wing.transform;
                wing.transform.localPosition=new Vector3(side==0?-xSpread:xSpread,height,zDepth);
                wing.transform.localScale=new Vector3((side==0?-1:1)*scale,scale,scale);
                wing.AddComponent<MeshFilter>().sharedMesh=mesh;var r=wing.AddComponent<MeshRenderer>();r.sharedMaterial=core;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                AddEnergyEdges(wing.transform,v,4,.036f,"BetaSupporterEnergyEdge");
            }
            lastPosition=transform.position;
        }

        public void BuildPlague(Transform visual,bool isPreview,HeroId hero)
        {
            if(mesh!=null)return;preview=isPreview;betaSupporter=false;plague=true;deluxe=false;demon=false;angel=false;rgbRift=false;
            Shader coreShader=WingCoreShader(),edgeShader=WingEnergyShader();if(coreShader==null||edgeShader==null)return;

            // Moss-green diseased plates with restrained toxic seams, tied to Green Planet.
            core=CreateWingMaterial(coreShader,"DF_PlagueWingCore",new Color(.15f,.28f,.075f));
            edge=CreateWingMaterial(edgeShader,"DF_PlagueWingToxin",new Color(.44f,.88f,.14f));
            if(core.HasProperty("_Metallic"))core.SetFloat("_Metallic",.08f);
            if(core.HasProperty("_Smoothness"))core.SetFloat("_Smoothness",.34f);
            energyColor=new Color(.48f,1f,.14f);
            EnableWingEmission(core,new Color(.18f,.44f,.08f)*.12f);
            EnableWingEmission(edge,energyColor*1.55f);

            var v=new System.Collections.Generic.List<Vector3>();var t=new System.Collections.Generic.List<int>();
            float[] tipX={1.02f,1.22f,1.08f};
            float[] tipY={1.12f,.38f,-.48f};
            float[] shoulderDrop={.34f,.18f,.31f};
            for(int blade=0;blade<3;blade++)
            {
                float rootX=.16f+blade*.055f;
                float rootY=.32f-blade*.30f;
                int n=v.Count;
                v.Add(new Vector3(rootX,rootY,0));
                v.Add(new Vector3(tipX[blade],tipY[blade],-.09f));
                v.Add(new Vector3(tipX[blade]-.30f,tipY[blade]-shoulderDrop[blade],.025f));
                v.Add(new Vector3(rootX+.12f,rootY-.17f,.018f));
                t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            AddBackFaces(v,t);
            mesh=new Mesh{name="DF_PlagueWingLeaves"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();

            GetHeroWingMount(hero,.84f,out float scale,out float xSpread,out float height,out float zDepth);
            for(int side=0;side<2;side++)
            {
                var wing=new GameObject(side==0?"DF_PlagueWingLeft":"DF_PlagueWingRight");wing.transform.SetParent(visual,false);wings[side]=wing.transform;
                wing.transform.localPosition=new Vector3(side==0?-xSpread:xSpread,height,zDepth);
                wing.transform.localScale=new Vector3((side==0?-1:1)*scale,scale,scale);
                wing.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=wing.AddComponent<MeshRenderer>();r.sharedMaterial=core;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                AddEnergyEdges(wing.transform,v,3,.028f,"PlagueToxinVein");

                var toxicNode=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                toxicNode.name="DF_PlagueToxinNode";
                toxicNode.transform.SetParent(wing.transform,false);
                toxicNode.transform.localPosition=new Vector3(.31f,.08f,.025f);
                toxicNode.transform.localScale=Vector3.one*.060f;
                var collider=toxicNode.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}
                var nr=toxicNode.GetComponent<MeshRenderer>();nr.sharedMaterial=edge;nr.shadowCastingMode=ShadowCastingMode.Off;nr.receiveShadows=false;
            }
            lastPosition=transform.position;
        }

        public void BuildDeluxe(Transform visual,bool isPreview,HeroId hero)
        {
            if(mesh!=null)return;preview=isPreview;deluxe=true;demon=false;betaSupporter=false;plague=false;angel=false;rgbRift=false;
            Shader surface=WingCoreShader(),energy=RuntimeShaderLibrary.Unlit;if(surface==null||energy==null)return;
            core=CreateWingMaterial(surface,"DF_DeluxeSilver",new Color(.16f,.21f,.26f));
            facet=CreateWingMaterial(surface,"DF_DeluxePolishedCrystal",new Color(.82f,.90f,.98f));
            edge=CreateWingMaterial(energy,"DF_DeluxeWhiteFractures",Color.white);
            foreach(Material material in new[]{core,facet})
            {
                if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",.82f);
                if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.86f);
            }
            energyColor=Color.white;
            // Keep silver and crystal non-blown-out so their metallic facets stay distinct from the white energy seams.
            EnableWingEmission(core,new Color(.52f,.62f,.74f)*.10f);
            EnableWingEmission(facet,new Color(.88f,.95f,1f)*.16f);
            edge.EnableKeyword("_EMISSION");edge.SetColor("_EmissionColor",energyColor*1.65f);
            var vertices=new System.Collections.Generic.List<Vector3>();
            var triangles=new[]{new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>(),new System.Collections.Generic.List<int>()};
            int crystal=0;
            for(int row=0;row<3;row++)for(int column=0;column<7;column++)
            {
                float t=column/6f;
                Vector3 root=new Vector3(.26f+.09f*column+.015f*row,
                    .50f+Mathf.Sin(t*Mathf.PI)*.72f-.23f*row,-.035f*row);
                Vector3 tip=new Vector3(.40f+.085f*column-.05f*row,
                    root.y-.42f-.055f*column-.12f*row,-.11f-.035f*row);
                AddCrystal(vertices,triangles,root,tip,.10f-.009f*row,.075f,crystal++);
            }
            for(int column=0;column<7;column++)
            {
                float t=column/6f;
                AddCrystal(vertices,triangles,new Vector3(.18f+.08f*column,.35f+.06f*column,.025f),
                    new Vector3(.38f+.075f*column,.70f+Mathf.Sin(t*Mathf.PI*.8f)*.70f,-.055f),
                    .12f,.09f,crystal++);
            }
            mesh=new Mesh{name="DF_DeluxeFacetedCrystalWings"};
            mesh.SetVertices(vertices);mesh.subMeshCount=3;
            for(int i=0;i<3;i++)mesh.SetTriangles(triangles[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            GetHeroWingMount(hero,.92f,out float scale,out float xSpread,out float height,out float zDepth);
            for(int side=0;side<2;side++)
            {
                var wing=new GameObject(side==0?"DF_DeluxeWingLeft":"DF_DeluxeWingRight");
                wing.transform.SetParent(visual,false);wings[side]=wing.transform;
                wing.transform.localPosition=new Vector3(side==0?-xSpread:xSpread,height,zDepth);
                wing.transform.localScale=new Vector3((side==0?-1:1)*scale,scale,scale);
                wing.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=wing.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{core,facet,edge};
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            lastPosition=transform.position;
        }

        public void BuildDemon(Transform visual,bool isPreview,HeroId hero)
        {
            if(mesh!=null)return;preview=isPreview;demon=true;deluxe=false;betaSupporter=false;plague=false;angel=false;rgbRift=false;
            Shader surface=WingCoreShader(),energy=WingEnergyShader();if(surface==null||energy==null)return;

            // Submesh 0: Charred obsidian devil bone structure
            core=CreateWingMaterial(surface,"DF_DemonObsidianBone",new Color(.09f,.022f,.025f));
            // Submesh 1: Deep blood-crimson leathery bat membrane
            facet=CreateWingMaterial(surface,"DF_DemonCrimsonMembrane",new Color(.52f,.045f,.055f));
            // Submesh 2: Hellfire molten magma veins, claws and devil horn spikes
            edge=CreateWingMaterial(energy,"DF_DemonHellfireClaws",new Color(1f,.28f,.05f));

            if(core.HasProperty("_Metallic"))core.SetFloat("_Metallic",.62f);
            if(core.HasProperty("_Smoothness"))core.SetFloat("_Smoothness",.58f);
            if(facet.HasProperty("_Metallic"))facet.SetFloat("_Metallic",.14f);
            if(facet.HasProperty("_Smoothness"))facet.SetFloat("_Smoothness",.32f);

            energyColor=new Color(1f,.26f,.06f);
            EnableWingEmission(core,new Color(.24f,.03f,.02f)*.12f);
            EnableWingEmission(facet,new Color(.75f,.08f,.04f)*.18f);
            EnableWingEmission(edge,energyColor*1.85f);

            var vertices=new System.Collections.Generic.List<Vector3>();
            var triangles=new[]{
                new System.Collections.Generic.List<int>(), // 0: obsidian bone struts
                new System.Collections.Generic.List<int>(), // 1: leathery crimson bat membranes
                new System.Collections.Generic.List<int>()  // 2: glowing hellfire horn spikes & magma veins
            };

            // Anatomical Devil / Bat Wing joints (in local right-wing +X space):
            Vector3 shoulder=new Vector3(.12f,.28f,.01f);
            Vector3 elbow=new Vector3(.48f,.84f,-.05f);
            Vector3 wrist=new Vector3(.92f,1.22f,-.10f);

            // 4 sweeping bat-finger phalanges radiating from the apex wrist joint + lower heel spur
            Vector3[] fingerTips=
            {
                new Vector3(1.78f,1.42f,-.18f), // Outer primary wingtip
                new Vector3(1.62f,.68f,-.15f),  // Upper-mid phalanx
                new Vector3(1.26f,-.12f,-.11f), // Lower-mid phalanx
                new Vector3(.76f,-.58f,-.06f),  // Inner trailing phalanx
                new Vector3(.32f,-.38f,-.02f)   // Basal devil heel spur
            };

            // 1. Thick charred obsidian arm bones (shoulder -> elbow -> wrist)
            AddCrystal(vertices,triangles,shoulder,elbow,.085f,.065f,0);
            AddCrystal(vertices,triangles,elbow,wrist,.078f,.060f,0);

            // 2. Devil Thumb Claw & Apex Horn protruding upward from the wrist joint
            AddDemonBone(vertices,triangles[0],wrist,wrist+new Vector3(-.12f,.42f,-.04f),.058f,.045f);
            AddDemonBone(vertices,triangles[2],wrist+new Vector3(-.08f,.28f,-.03f),wrist+new Vector3(-.18f,.58f,-.06f),.038f,.032f);
            AddDemonBone(vertices,triangles[2],elbow,elbow+new Vector3(-.10f,.28f,-.02f),.034f,.028f);

            // 3. Long curved bat finger ribs + glowing hellfire claw tips
            for(int f=0;f<fingerTips.Length;f++)
            {
                Vector3 origin=f<4?wrist:shoulder;
                Vector3 knuckle=Vector3.Lerp(origin,fingerTips[f],.52f)+new Vector3(.04f,.06f,-.02f);
                float ribW=Mathf.Lerp(.056f,.034f,f/4f);
                AddDemonBone(vertices,triangles[0],origin,knuckle,ribW,ribW*.78f);
                AddDemonBone(vertices,triangles[0],knuckle,fingerTips[f],ribW*.75f,ribW*.60f);

                // Glowing magma veins running along each phalanx rib
                AddDemonBone(vertices,triangles[2],Vector3.Lerp(origin,knuckle,.15f),Vector3.Lerp(knuckle,fingerTips[f],.85f),ribW*.36f,ribW*.42f);

                // Razor hellfire claw at every finger tip
                Vector3 clawDir=(fingerTips[f]-knuckle).normalized;
                AddDemonBone(vertices,triangles[2],fingerTips[f]-clawDir*.05f,fingerTips[f]+clawDir*.18f+new Vector3(.02f,-.05f,-.02f),.028f,.024f);
            }

            // 4. Scalloped leathery bat webbing stretched between the finger ribs
            for(int f=0;f<fingerTips.Length-1;f++)
            {
                Vector3 hub=f<3?wrist:Vector3.Lerp(wrist,shoulder,.45f);
                Vector3 tipA=fingerTips[f];
                Vector3 tipB=fingerTips[f+1];
                // Deep inward scallop arch between tips for authentic bat/devil wing silhouette
                Vector3 archMid=Vector3.Lerp(tipA,tipB,.5f);
                Vector3 inward=(hub-archMid).normalized;
                Vector3 scallopApex=archMid+inward*.24f+new Vector3(0,0,.015f);

                AddDoubleSidedTri(vertices,triangles[1],hub,tipA,scallopApex);
                AddDoubleSidedTri(vertices,triangles[1],hub,scallopApex,tipB);
                // Glowing magma arterial seam along the scalloped trailing edge
                AddDemonBone(vertices,triangles[2],tipA,scallopApex,.018f,.016f);
                AddDemonBone(vertices,triangles[2],scallopApex,tipB,.018f,.016f);
            }

            // Inner propatagium & axillary membrane connecting shoulder -> elbow -> wrist -> inner spur
            AddDoubleSidedTri(vertices,triangles[1],shoulder,elbow,wrist);
            AddDoubleSidedTri(vertices,triangles[1],shoulder,wrist,fingerTips[3]);
            AddDoubleSidedTri(vertices,triangles[1],shoulder,fingerTips[3],fingerTips[4]);

            mesh=new Mesh{name="DF_DemonDevilBatWings"};
            mesh.SetVertices(vertices);mesh.subMeshCount=3;
            for(int i=0;i<3;i++)mesh.SetTriangles(triangles[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();

            GetHeroWingMount(hero,1.02f,out float scale,out float xSpread,out float height,out float zDepth);
            for(int side=0;side<2;side++)
            {
                var wing=new GameObject(side==0?"DF_DemonWingLeft":"DF_DemonWingRight");
                wing.transform.SetParent(visual,false);wings[side]=wing.transform;
                wing.transform.localPosition=new Vector3(side==0?-xSpread:xSpread,height,zDepth);
                wing.transform.localScale=new Vector3((side==0?-1:1)*scale,scale,scale);
                wing.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=wing.AddComponent<MeshRenderer>();renderer.sharedMaterials=new[]{core,facet,edge};
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            lastPosition=transform.position;
        }

        private static void AddDemonBone(System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<int> submeshTris,Vector3 root,Vector3 tip,float width,float depth)
        {
            Vector3 axis=(tip-root).normalized;
            Vector3 across=new Vector3(-axis.y,axis.x,0).normalized*width;
            Vector3 mid=Vector3.Lerp(root,tip,.38f);
            Vector3[] pts={root,mid+across,tip,mid-across,mid+Vector3.forward*depth,mid-Vector3.forward*depth};
            int[] faces={0,1,4,1,2,4,2,3,4,3,0,4,1,0,5,2,1,5,3,2,5,0,3,5};
            for(int f=0;f<8;f++)
            {
                for(int c=0;c<3;c++){submeshTris.Add(vertices.Count);vertices.Add(pts[faces[f*3+c]]);}
                for(int c=2;c>=0;c--){submeshTris.Add(vertices.Count);vertices.Add(pts[faces[f*3+c]]);}
            }
        }

        private static void AddDoubleSidedTri(System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<int> submeshTris,Vector3 a,Vector3 b,Vector3 c)
        {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            submeshTris.Add(n);submeshTris.Add(n+1);submeshTris.Add(n+2);
            vertices.Add(a);vertices.Add(c);vertices.Add(b);
            submeshTris.Add(n+3);submeshTris.Add(n+4);submeshTris.Add(n+5);
        }

        private static void AddCrystal(System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<int>[] triangles,Vector3 root,Vector3 tip,float width,float depth,int crystal)
        {
            Vector3 axis=(tip-root).normalized;
            Vector3 across=new Vector3(-axis.y,axis.x,0).normalized*width;
            Vector3 shoulder=Vector3.Lerp(root,tip,.32f);
            Vector3 ridge=Vector3.Lerp(root,tip,.40f);
            Vector3[] points={root,shoulder+across,tip,shoulder-across,
                ridge+Vector3.forward*depth,ridge-Vector3.forward*depth};
            int[] faces={0,1,4,1,2,4,2,3,4,3,0,4,1,0,5,2,1,5,3,2,5,0,3,5};
            for(int face=0;face<8;face++)
            {
                int material=face==1&&crystal%3==0?2:(face+crystal)%2;
                for(int corner=0;corner<3;corner++)
                {triangles[material].Add(vertices.Count);vertices.Add(points[faces[face*3+corner]]);}
                for(int corner=2;corner>=0;corner--)
                {triangles[material].Add(vertices.Count);vertices.Add(points[faces[face*3+corner]]);}
            }
        }

        private static Shader WingCoreShader()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return RuntimeShaderLibrary.Lit;
#else
            return Shader.Find("Universal Render Pipeline/Lit")??RuntimeShaderLibrary.Lit??Shader.Find("Standard");
#endif
        }

        private static Shader WingEnergyShader()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return RuntimeShaderLibrary.Unlit;
#else
            return Shader.Find("Universal Render Pipeline/Lit")??RuntimeShaderLibrary.Unlit??Shader.Find("Standard");
#endif
        }

        private static Material CreateWingMaterial(Shader shader,string name,Color color)
        {
            if(shader==null)return null;
            var material=new Material(shader){name=name};
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
            if(material.HasProperty("_Color"))material.SetColor("_Color",color);
            else if(!material.HasProperty("_BaseColor"))material.color=color;
            return material;
        }

        private static void EnableWingEmission(Material material,Color emission)
        {
            if(material==null)return;
            material.EnableKeyword("_EMISSION");
            if(material.HasProperty("_EmissionColor"))material.SetColor("_EmissionColor",emission);
        }

        /// <summary>
        /// Calibrated per-hero upper-back socket position and proportional wing scale in DF_VisualRoot space.
        /// Accounts for Andromeda Timmy's 0.70x foot-anchored model scale as well as slender vs heavy tank frames.
        /// </summary>
        internal static void GetHeroWingMount(HeroId hero,float styleMultiplier,out float scale,out float xSpread,out float yHeight,out float zDepth)
        {
            float heroFactor;
            switch(hero)
            {
                case HeroId.Timmy:
                    // Timmy's authored mesh sits at y=-0.96 with 0.70x scale, placing his upper back around y=-0.16, z=-0.20.
                    heroFactor=.58f;
                    xSpread=.080f;
                    yHeight=-.16f;
                    zDepth=-.20f;
                    break;
                case HeroId.Nyra:
                    heroFactor=.80f;
                    xSpread=.105f;
                    yHeight=.19f;
                    zDepth=-.24f;
                    break;
                case HeroId.Mira:
                    heroFactor=.82f;
                    xSpread=.11f;
                    yHeight=.20f;
                    zDepth=-.25f;
                    break;
                case HeroId.Elyra:
                    heroFactor=.84f;
                    xSpread=.11f;
                    yHeight=.21f;
                    zDepth=-.25f;
                    break;
                case HeroId.Veyr:
                    heroFactor=.88f;
                    xSpread=.12f;
                    yHeight=.21f;
                    zDepth=-.27f;
                    break;
                case HeroId.Traveler:
                    heroFactor=.90f;
                    xSpread=.125f;
                    yHeight=.22f;
                    zDepth=-.29f;
                    break;
                case HeroId.VoidKnight:
                    heroFactor=.96f;
                    xSpread=.135f;
                    yHeight=.24f;
                    zDepth=-.30f;
                    break;
                case HeroId.Nerok:
                    heroFactor=1.04f;
                    xSpread=.145f;
                    yHeight=.26f;
                    zDepth=-.34f;
                    break;
                case HeroId.Kaelon:
                    heroFactor=1.06f;
                    xSpread=.15f;
                    yHeight=.27f;
                    zDepth=-.35f;
                    break;
                case HeroId.Rook:
                    heroFactor=1.08f;
                    xSpread=.155f;
                    yHeight=.28f;
                    zDepth=-.35f;
                    break;
                default:
                    // BOLT-7 (root anchored at feet y=-0.98, scale 0.85) or fallback hero
                    heroFactor=.96f;
                    xSpread=.14f;
                    yHeight=1.36f;
                    zDepth=-.32f;
                    break;
            }
            scale=heroFactor*styleMultiplier*WingSize;
        }

        private void AddEnergyEdges(Transform wing,System.Collections.Generic.List<Vector3> vertices,int bladeCount,float width,string label)
        {
            for(int blade=0;blade<bladeCount;blade++)
            {
                var seam=new GameObject(label);seam.transform.SetParent(wing,false);
                var line=seam.AddComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=edge;line.positionCount=3;line.widthMultiplier=width;
                int n=blade*4;line.SetPosition(0,vertices[n]);line.SetPosition(1,vertices[n+1]);line.SetPosition(2,vertices[n+2]);line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            }
        }

        private static void AddBackFaces(System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<int> triangles)
        {
            int frontCount=vertices.Count,frontIndices=triangles.Count;
            for(int i=0;i<frontCount;i++)vertices.Add(vertices[i]);
            for(int i=0;i<frontIndices;i+=3){triangles.Add(triangles[i+2]+frontCount);triangles.Add(triangles[i+1]+frontCount);triangles.Add(triangles[i]+frontCount);}
        }

        public void Pulse(){pulseUntil=Time.unscaledTime+.24f;}
        void LateUpdate()
        {
            if(mesh==null)return;
            float dt=preview?Time.unscaledDeltaTime:Time.deltaTime;if(dt<=0)return;
            Vector3 d=transform.position-lastPosition;lastPosition=transform.position;d.y=0;
            float speed=d.magnitude/Mathf.Max(.001f,dt);if(speed>20)speed=0;
            motion=Mathf.Lerp(motion,Mathf.Clamp01(speed/6),1-Mathf.Exp(-dt*8));
            float time=preview?Time.unscaledTime:Time.time;
            float pulse=Mathf.Clamp01((pulseUntil-Time.unscaledTime)/.24f);
            for(int i=0;i<2;i++)if(wings[i]!=null)
            {
                float side=i==0?-1:1;
                if(angel)
                    wings[i].localRotation=Quaternion.Euler(4+motion*4,side*(10+motion*7+Mathf.Sin(time*1.05f)*4-pulse*3),side*(3+Mathf.Sin(time*.8f)*1.5f));
                else if(rgbRift)
                    wings[i].localRotation=Quaternion.Euler(5+motion*5,side*(12+motion*8+Mathf.Sin(time*1.1f)*2-pulse*4),side*(4+Mathf.Sin(time*.8f)*1.5f));
                else if(demon)
                    wings[i].localRotation=Quaternion.Euler(6+motion*7+Mathf.Sin(time*1.3f)*1.6f,side*(15+motion*10+Mathf.Sin(time*1.45f)*3.8f-pulse*6),side*(6+Mathf.Sin(time*.95f)*2.2f));
                else if(deluxe)
                    wings[i].localRotation=Quaternion.Euler(5+motion*5,side*(14+motion*8+Mathf.Sin(time*1.1f)*2-pulse*4),side*(4+Mathf.Sin(time*.8f)*1.5f));
                else if(plague)
                    wings[i].localRotation=Quaternion.Euler(7+motion*6+Mathf.Sin(time*1.15f)*1.4f,side*(16+motion*9+Mathf.Sin(time*1.05f)*3.2f-pulse*5),side*(7+Mathf.Sin(time*.72f)*2.8f));
                else if(betaSupporter)
                    wings[i].localRotation=Quaternion.Euler(5+motion*7,side*(18+motion*10+Mathf.Sin(time*1.35f)*2.4f-pulse*5),side*(5+Mathf.Sin(time*.85f)*2));
                else
                    wings[i].localRotation=Quaternion.Euler(10+motion*12,side*(12+motion*14+Mathf.Sin(time*1.8f)*3-pulse*8),0);
            }
            if(rgbRift&&edge!=null&&facet!=null)
            {
                float hue=Mathf.Repeat(time/6f,1f);
                edge.SetFloat("_HueShift",hue);
                edge.SetFloat("_Intensity",1.55f+Mathf.Sin(time*1.8f)*.16f+pulse*.45f);
            }
            else if(edge!=null)
            {
                float baseIntensity=demon?1.75f:deluxe?1.55f:angel?1.35f:plague?1.42f:betaSupporter?1.58f:1.45f;
                float wave=demon?Mathf.Sin(time*2.3f)*.22f:plague?Mathf.Sin(time*1.45f)*.12f:betaSupporter?Mathf.Sin(time*1.8f)*.15f:Mathf.Sin(time*2.1f)*.14f;
                float pulseBoost=demon?.75f:plague?.45f:betaSupporter?.65f:.55f;
                Color dynamicEmission=energyColor*(baseIntensity+wave+pulse*pulseBoost);
                edge.SetColor("_EmissionColor",dynamicEmission);
                if(angel&&edge.HasProperty("_BaseColor"))edge.SetColor("_BaseColor",dynamicEmission);
            }
        }
        void OnDestroy(){if(mountMesh!=null)Destroy(mountMesh);if(mesh!=null)Destroy(mesh);if(core!=null)Destroy(core);if(edge!=null)Destroy(edge);if(facet!=null)Destroy(facet);}
    }
}
