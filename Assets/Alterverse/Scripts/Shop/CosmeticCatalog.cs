using System.Collections.Generic;
using Alterverse.Match;
using Alterverse.Profile;
using UnityEngine;

namespace Alterverse.Shop
{
    public enum CosmeticCategory { Skins, Wings, Trails, SpawnEffects, RecallEffects, Emotes }
    public sealed class CosmeticDefinition
    {
        public readonly UniversalHeroCosmetic Id;
        public readonly string Name, OwnedKey, Description, PriceLabel, BonusLabel, PurchaseSku, HeadwearResource;
        public readonly int Price;
        public readonly CosmeticCategory Category;
        public readonly Color Accent;
        public readonly bool Headwear, Purchasable;
        public float ProgressionPercent=>WingMatchRewardBonus.Percent(Id);
        public CosmeticDefinition(UniversalHeroCosmetic id,string name,int price,string ownedKey,CosmeticCategory category,string description,Color accent,
            bool headwear=false,bool purchasable=true,string unlockLabel=null,string purchaseSku="",string headwearResource=null)
        {
            Id=id;Name=name;Price=price;OwnedKey=ownedKey;Category=category;Description=description;Accent=accent;
            Headwear=headwear;Purchasable=purchasable;PurchaseSku=purchaseSku;HeadwearResource=headwearResource;
            PriceLabel=unlockLabel??(price==0?"FREE":price.ToString("N0")+" SHARDS");
            float bonus=WingMatchRewardBonus.Percent(id);
            BonusLabel=bonus==0?"NO PROGRESSION BONUS":WingMatchRewardBonus.ShopBonus(id);
        }
    }
    // Add a definition here to expose supported visual content in both collection views.
    // New geometry still belongs in the existing hero visual builders, never the menu.
    public static class CosmeticCatalog
    {
        private static readonly CosmeticDefinition[] definitions={
            new(UniversalHeroCosmetic.Original,"ORIGINAL",0,"",CosmeticCategory.Skins,"The hero's original appearance.",new Color(.48f,.65f,.72f)),
            new(UniversalHeroCosmetic.Voidfall,UniversalSkin.Name,UniversalSkin.Price,UniversalSkin.OwnedKey,CosmeticCategory.Wings,"Fractured violet wings. Preserves the hero's original colors.",new Color(.64f,.43f,.94f)),
            new(UniversalHeroCosmetic.PlagueWings,PlagueWings.Name,PlagueWings.Price,PlagueWings.OwnedKey,CosmeticCategory.Wings,"Toxic wings from the Green Planet.",new Color(.44f,.85f,.27f)),
            new(UniversalHeroCosmetic.BetaSupporterWings,BetaSupporterWings.Name,BetaSupporterWings.Price,BetaSupporterWings.OwnedKey,CosmeticCategory.Wings,"Crimson dimensional wings for Beta Supporters.",new Color(.95f,.26f,.36f)),
            new(UniversalHeroCosmetic.AngelWings,AngelWings.Name,AngelWings.Price,AngelWings.OwnedKey,CosmeticCategory.Wings,"Golden feathered wings with warm radiant quills and an aureole.",new Color(1f,.78f,.30f)),
            new(UniversalHeroCosmetic.RgbRiftWings,RgbRiftWings.Name,RgbRiftWings.Price,RgbRiftWings.OwnedKey,CosmeticCategory.Wings,"Articulated anthracite metal wings with flowing RGB light strips.",new Color(.16f,.78f,1f)),
            new(UniversalHeroCosmetic.DeluxeWings,DeluxeWings.Name,DeluxeWings.Price,DeluxeWings.OwnedKey,CosmeticCategory.Wings,"Faceted silver crystal wings with icy cyan fractures.",new Color(.72f,.92f,1f)),
            new(UniversalHeroCosmetic.DemonWings,DemonWings.Name,DemonWings.Price,DemonWings.OwnedKey,CosmeticCategory.Wings,"Infernal devil bat wings forged from charred obsidian bone, blood-crimson webbing and hellfire claws.",new Color(.96f,.18f,.12f)),
            new(UniversalHeroCosmetic.BetaCap,HeadwearSelection.BetaCapName,0,HeadwearSelection.BetaCapOwnedKey,CosmeticCategory.Skins,
                "Exclusive BETA cap. Separate headwear slot for every hero; can be worn with wings.",new Color(.45f,.83f,1f),
                headwear:true,purchasable:false,unlockLabel:"PREMIUM BATTLE PASS / LEVEL 50",headwearResource:"BetaCap"),
            new(UniversalHeroCosmetic.UfoTestHat,HeadwearSelection.UfoName,HeadwearSelection.UfoPrice,HeadwearSelection.UfoOwnedKey,
                CosmeticCategory.Skins,"A playful UFO with crooked antennae. Separate headwear slot; wear it with wings.",
                new Color(.25f,.9f,.7f),headwear:true,purchaseSku:"ufo_test_hat",headwearResource:"UfoTestHat"),
            new(UniversalHeroCosmetic.WizardHat,"ASTRAL WIZARD",HeadwearSelection.ShopPrice,"DF_HeadwearOwned_WizardHat",CosmeticCategory.Skins,
                "A crooked violet wizard hat with embroidered stars and a moonstone buckle.",new Color(.65f,.38f,.95f),
                headwear:true,purchaseSku:"wizard_hat",headwearResource:"WizardHat"),
            new(UniversalHeroCosmetic.PropellerCap,"SKY SPINNER",HeadwearSelection.ShopPrice,"DF_HeadwearOwned_PropellerCap",CosmeticCategory.Skins,
                "A cheerful four-panel cap with a colorful three-blade propeller.",new Color(.20f,.80f,.70f),
                headwear:true,purchaseSku:"propeller_cap",headwearResource:"PropellerCap"),
            new(UniversalHeroCosmetic.MushroomHat,"COSMIC MUSHROOM",HeadwearSelection.ShopPrice,"DF_HeadwearOwned_MushroomHat",CosmeticCategory.Skins,
                "A red mushroom canopy with cream spots and a soft fitted headband.",new Color(.95f,.30f,.35f),
                headwear:true,purchaseSku:"mushroom_hat",headwearResource:"MushroomHat"),
            new(UniversalHeroCosmetic.TvHead,"CYBER TV HEAD",150,"DF_HeadwearOwned_TvHead",CosmeticCategory.Skins,
                "Full-head retro monitor helmet with a glowing neon pixel face and dual rabbit-ear antennas.",new Color(.18f,.92f,1f),
                headwear:true,purchaseSku:"tv_head",headwearResource:"TvHead"),
            new(UniversalHeroCosmetic.SharkHeadMask,"APEX SHARK JAWS",150,"DF_HeadwearOwned_SharkHeadMask",CosmeticCategory.Skins,
                "Full-head deep-sea shark helmet with razor teeth jaws, dorsal fin and glowing predator eyes.",new Color(.22f,.62f,.98f),
                headwear:true,purchaseSku:"shark_head_mask",headwearResource:"SharkHeadMask"),
            new(UniversalHeroCosmetic.CyberPumpkinHead,"NEON JACK-O'-HEAD",150,"DF_HeadwearOwned_CyberPumpkinHead",CosmeticCategory.Skins,
                "Full-head cosmic pumpkin helmet with glowing plasma eyes, carved grin and twisted vine stem.",new Color(1f,.52f,.14f),
                headwear:true,purchaseSku:"cyber_pumpkin_head",headwearResource:"CyberPumpkinHead"),
            new(UniversalHeroCosmetic.CardboardRobotHead,"MECHA BOX MK-0",100,"DF_HeadwearOwned_CardboardRobotHead",CosmeticCategory.Skins,
                "Full-head DIY cardboard box robot helmet with packing tape, glowing visor slots and tin-foil dish.",new Color(.82f,.64f,.42f),
                headwear:true,purchaseSku:"cardboard_robot_head",headwearResource:"CardboardRobotHead"),
            new(UniversalHeroCosmetic.GoldenCrown,"ROYAL EMPEROR CROWN",200,"DF_HeadwearOwned_GoldenCrown",CosmeticCategory.Skins,
                "Gleaming solid-gold imperial crown set with ruby, emerald and sapphire gems over crimson velvet.",new Color(1f,.82f,.22f),
                headwear:true,purchaseSku:"golden_crown",headwearResource:"GoldenCrown"),
            new(UniversalHeroCosmetic.VikingHelm,"VALHALLA HORNED HELM",150,"DF_HeadwearOwned_VikingHelm",CosmeticCategory.Skins,
                "Forged Nordic steel war-helm with riveted brow-plate, nose guard and sweeping ivory horns.",new Color(.76f,.80f,.88f),
                headwear:true,purchaseSku:"viking_helm",headwearResource:"VikingHelm"),
            new(UniversalHeroCosmetic.ChefHat,"GALACTIC MASTER CHEF",100,"DF_HeadwearOwned_ChefHat",CosmeticCategory.Skins,
                "Tall, puffy white master-chef toque with pleated cloud folds and a crimson-gold ribbon band.",new Color(.96f,.96f,.98f),
                headwear:true,purchaseSku:"chef_hat",headwearResource:"ChefHat"),
            new(UniversalHeroCosmetic.PirateHat,"VOID CAPTAIN TRICORNE",150,"DF_HeadwearOwned_PirateHat",CosmeticCategory.Skins,
                "Wide-brimmed space-pirate captain tricorne with gold trim, skull crest and scarlet feather plume.",new Color(.92f,.24f,.34f),
                headwear:true,purchaseSku:"pirate_hat",headwearResource:"PirateHat"),
            new(UniversalHeroCosmetic.AstronautHelmet,"DEEP SPACE ASTRO VISOR",450,"DF_HeadwearOwned_AstronautHelmet",CosmeticCategory.Skins,
                "Full-head pressurized orbital EVA helmet with reflective gold solar visor, comms arrays and life-support collar.",new Color(1f,.78f,.24f),
                headwear:true,purchaseSku:"astronaut_helmet",headwearResource:"AstronautHelmet"),
            new(UniversalHeroCosmetic.PlagueDoctorMask,"ALCHEMIST PLAGUE BEAK",600,"DF_HeadwearOwned_PlagueDoctorMask",CosmeticCategory.Skins,
                "Full-head obsidian leather alchemist mask with brass-riveted curved beak, wide brimmed hat and glowing emerald lenses.",new Color(.24f,.96f,.42f),
                headwear:true,purchaseSku:"plague_doctor_mask",headwearResource:"PlagueDoctorMask"),
            new(UniversalHeroCosmetic.SamuraiKabuto,"SHOGUN CRESCENT KABUTO",900,"DF_HeadwearOwned_SamuraiKabuto",CosmeticCategory.Skins,
                "Lacquer-black and crimson Shogun war kabuto with layered shikoro neck plates and a gleaming golden crescent maedate crest.",new Color(.96f,.22f,.26f),
                headwear:true,purchaseSku:"samurai_kabuto",headwearResource:"SamuraiKabuto"),
            new(UniversalHeroCosmetic.CyberKitsuneMask,"NEON KITSUNE SPIRIT HEAD",1200,"DF_HeadwearOwned_CyberKitsuneMask",CosmeticCategory.Skins,
                "Full-head porcelain-white cyber fox spirit mask with tall fox ears, crimson markings and glowing cyan plasma whiskers.",new Color(.18f,.94f,1f),
                headwear:true,purchaseSku:"cyber_kitsune_mask",headwearResource:"CyberKitsuneMask"),
            new(UniversalHeroCosmetic.AnubisJackalHead,"PHARAOH ANUBIS JACKAL",1800,"DF_HeadwearOwned_AnubisJackalHead",CosmeticCategory.Skins,
                "Full-head obsidian and solid-gold Egyptian jackal god helmet with towering ears, lapis nemes stripes and blazing sun-god eyes.",new Color(1f,.80f,.18f),
                headwear:true,purchaseSku:"anubis_jackal_head",headwearResource:"AnubisJackalHead"),
            new(UniversalHeroCosmetic.DragoncallerHelm,"DRAGONLORD WYRM HELM",2500,"DF_HeadwearOwned_DragoncallerHelm",CosmeticCategory.Skins,
                "Masterwork dragon-scale war helm with swept draconic horns, dorsal ridge spikes and a glowing molten core crest.",new Color(1f,.44f,.12f),
                headwear:true,purchaseSku:"dragoncaller_helm",headwearResource:"DragoncallerHelm"),
            new(UniversalHeroCosmetic.CelestialArchangelHalo,"SERAPHIM SOLAR CROWN & HALO",3500,"DF_HeadwearOwned_CelestialArchangelHalo",CosmeticCategory.Skins,
                "Floating radiant golden archangel sun-ring halo suspended above an ornate winged celestial diadem.",new Color(1f,.88f,.36f),
                headwear:true,purchaseSku:"celestial_archangel_halo",headwearResource:"CelestialArchangelHalo"),
            new(UniversalHeroCosmetic.InfernalDemonSkull,"HELLFIRE ARCHDEMON SKULL",5000,"DF_HeadwearOwned_InfernalDemonSkull",CosmeticCategory.Skins,
                "Full-head charred obsidian demon overlord skull with massive curved ram horns, jagged fangs and blazing hellfire eye sockets.",new Color(.98f,.20f,.10f),
                headwear:true,purchaseSku:"infernal_demon_skull",headwearResource:"InfernalDemonSkull"),
            new(UniversalHeroCosmetic.DiamondEmperorCrown,"ASTRAL DIAMOND SOVEREIGN CROWN",8000,"DF_HeadwearOwned_DiamondEmperorCrown",CosmeticCategory.Skins,
                "Ultra-luxury platinum and pure diamond sovereign crown with levitating prism shards and starlight filigree.",new Color(.74f,.94f,1f),
                headwear:true,purchaseSku:"diamond_emperor_crown",headwearResource:"DiamondEmperorCrown"),
            new(UniversalHeroCosmetic.SingularityBlackHoleHead,"VOID SINGULARITY CORE HEAD",12000,"DF_HeadwearOwned_SingularityBlackHoleHead",CosmeticCategory.Skins,
                "Mythic full-head gravitational singularity core surrounded by dual tilted accretion rings and orbiting dark-matter satellites.",new Color(.72f,.28f,1f),
                headwear:true,purchaseSku:"singularity_black_hole_head",headwearResource:"SingularityBlackHoleHead")
        };
        public static IReadOnlyList<CosmeticDefinition> All { get; }=System.Array.AsReadOnly(definitions);
        public static CosmeticDefinition Find(UniversalHeroCosmetic id)
        {for(int i=0;i<definitions.Length;i++)if(definitions[i].Id==id)return definitions[i];return null;}
        public static bool IsOwned(UniversalHeroCosmetic id)
        {
            var definition=Find(id);if(definition==null)return false;
            if(id==UniversalHeroCosmetic.BetaCap&&!CosmeticProfile.IsTest)BattlePassProgress.ReconcileCosmeticRewards();
            return id==UniversalHeroCosmetic.Original||CosmeticProfile.GetInt(definition.OwnedKey,0)==1||
                id==UniversalHeroCosmetic.Voidfall&&CosmeticProfile.PaidVoidfall;
        }
        public static string Sku(UniversalHeroCosmetic id)
        {
            var definition=Find(id);
            if(definition!=null&&definition.Headwear)return definition.PurchaseSku;
            return id switch
            {
            UniversalHeroCosmetic.Voidfall=>"voidfall",
            UniversalHeroCosmetic.PlagueWings=>"plague_wings",
            UniversalHeroCosmetic.BetaSupporterWings=>"beta_supporter_wings",
            UniversalHeroCosmetic.DeluxeWings=>"deluxe_wings",
            UniversalHeroCosmetic.DemonWings=>"demon_wings",
            UniversalHeroCosmetic.AngelWings=>"angel_wings",
            UniversalHeroCosmetic.RgbRiftWings=>"rgb_rift_wings",
            _=>""
            };
        }
        public static AvatarPurchaseResult Purchase(UniversalHeroCosmetic id)
        {
            CosmeticProfile.Recover();
            var definition=Find(id);
            if(definition==null)return AvatarPurchaseResult.InvalidItem;
            if(IsOwned(id))return AvatarPurchaseResult.AlreadyOwned;
            if(!definition.Purchasable)return AvatarPurchaseResult.InvalidItem;
            if(CosmeticProfile.Balance<definition.Price)return AvatarPurchaseResult.InsufficientShards;
            if(!CosmeticProfile.IsTest&&PaidShardCommerce.Instance!=null&&PaidShardCommerce.Instance.Ready)
                return PlayerWallet.BeginServerPurchase(Sku(id))?AvatarPurchaseResult.Pending:AvatarPurchaseResult.InvalidItem;
            // Purchase grants account ownership only. Hero equip is an explicit inventory action.
            CosmeticProfile.Commit(
                new ProfileTransaction.Write("DF_Shards",(CosmeticProfile.IsTest?CosmeticProfile.Balance:PlayerWallet.EarnedBalance)-definition.Price),
                new ProfileTransaction.Write(definition.OwnedKey,1));
            if(!CosmeticProfile.IsTest)Alterverse.Audio.DimensionAudio.Play(Alterverse.Audio.DimensionSound.Purchase,.65f);
            return AvatarPurchaseResult.Purchased;
        }

        public static int RefundValue(UniversalHeroCosmetic id)
        {
            var definition=Find(id);
            if(definition==null||!definition.Purchasable||definition.Price<=0)return 0;
            return Mathf.RoundToInt(definition.Price*0.70f);
        }

        public static bool CanSell(UniversalHeroCosmetic id)
        {
            var definition=Find(id);
            if(definition==null||id==UniversalHeroCosmetic.Original||!definition.Purchasable||definition.Price<=0)return false;
            if(!IsOwned(id))return false;
            // Server-locked paid entitlement (without local key) cannot be locally revoked
            if(id==UniversalHeroCosmetic.Voidfall&&CosmeticProfile.PaidVoidfall&&CosmeticProfile.GetInt(definition.OwnedKey,0)!=1)return false;
            return true;
        }

        public static bool Sell(UniversalHeroCosmetic id,out int refund)
        {
            refund=0;
            CosmeticProfile.Recover();
            var definition=Find(id);
            if(definition==null||!CanSell(id))return false;
            refund=RefundValue(id);

            var writes=new System.Collections.Generic.List<ProfileTransaction.Write>
            {
                new("DF_Shards",(CosmeticProfile.IsTest?CosmeticProfile.Balance:PlayerWallet.EarnedBalance)+refund),
                new(definition.OwnedKey,0)
            };

            if(id==UniversalHeroCosmetic.Voidfall)
                writes.Add(new ProfileTransaction.Write(UniversalSkin.EquippedKey,0));

            for(int i=0;i<Alterverse.Characters.HeroIdentity.HeroCount;i++)
            {
                var hero=(Alterverse.Characters.HeroId)i;
                if(definition.Headwear)
                {
                    if(HeadwearSelection.EquippedFor(hero)==id)
                        writes.Add(new ProfileTransaction.Write(HeadwearSelection.HeroKey(hero),(int)UniversalHeroCosmetic.Original));
                }
                else
                {
                    if((UniversalHeroCosmetic)CosmeticProfile.GetInt(UniversalCosmeticSelection.HeroKey(hero),0)==id)
                        writes.Add(new ProfileTransaction.Write(UniversalCosmeticSelection.HeroKey(hero),(int)UniversalHeroCosmetic.Original));
                }
            }

            CosmeticProfile.Commit(writes.ToArray());
            if(!CosmeticProfile.IsTest)Alterverse.Audio.UiSoundRouter.PurchaseSuccess();
            return true;
        }
    }
}



