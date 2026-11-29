using System.Collections.Generic;
using UnityEngine;

namespace Alterverse.Shop
{
    // Shop and inventory share one cached, model-rendered thumbnail per wing.
    internal static class WingPreviewIcons
    {
        private static readonly Dictionary<UniversalHeroCosmetic,Texture2D> cache=new();
        internal static string ResourceFor(UniversalHeroCosmetic id)=>id switch
        {
            UniversalHeroCosmetic.Voidfall=>"Wings/VoidfallIcon",
            UniversalHeroCosmetic.PlagueWings=>"Wings/PlagueIcon",
            UniversalHeroCosmetic.BetaSupporterWings=>"Wings/BetaSupporterIcon",
            UniversalHeroCosmetic.DeluxeWings=>"Wings/DeluxeIcon",
            UniversalHeroCosmetic.AngelWings=>"Wings/AngelIcon",
            UniversalHeroCosmetic.RgbRiftWings=>"Wings/RgbIcon",
            _=>null
        };
        internal static Texture2D Load(UniversalHeroCosmetic id)
        {
            if(cache.TryGetValue(id,out Texture2D icon))return icon;
            if(id==UniversalHeroCosmetic.DemonWings)
            {
                icon=BuildDemonWingIcon();
                cache.Add(id,icon);
                return icon;
            }
            string path=ResourceFor(id);
            if(path==null)return null;
            icon=Resources.Load<Texture2D>(path);
            cache.Add(id,icon);
            return icon;
        }

        private static Texture2D BuildDemonWingIcon()
        {
            const int W=128,H=80;
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false)
            {
                name="DF_DemonWingIcon",
                wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear,
                hideFlags=HideFlags.HideAndDontSave
            };
            var px=new Color32[W*H];
            Color bone=new Color(.14f,.04f,.05f,1f);
            Color membrane=new Color(.68f,.08f,.09f,.94f);
            Color ember=new Color(1f,.34f,.08f,1f);

            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                float nx=(x-W*.5f)/(W*.5f);
                float ax=Mathf.Abs(nx);
                float ny=y/(float)(H-1);
                if(ax<.08f)continue;

                float topArc=.38f+Mathf.Sin(Mathf.Clamp01((ax-.08f)/.84f)*Mathf.PI)*.54f;
                float scallop=.12f+.14f*Mathf.Abs(Mathf.Sin((ax-.08f)*13.5f));
                if(ny<=topArc&&ny>=scallop&&ax<=.92f)
                {
                    bool isTopBone=ny>=topArc-.09f;
                    bool isRib=Mathf.Abs(Mathf.Sin((ax-.10f)*13.5f))<.16f;
                    bool isVein=Mathf.Abs(ny-Mathf.Lerp(scallop,topArc,.52f))<.035f;
                    Color c=isTopBone?bone:isRib?Color.Lerp(bone,ember,.65f):isVein?ember:Color.Lerp(membrane,ember,Mathf.Clamp01((ny-scallop)*.55f));
                    px[y*W+x]=c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false,true);
            return tex;
        }
    }
}
