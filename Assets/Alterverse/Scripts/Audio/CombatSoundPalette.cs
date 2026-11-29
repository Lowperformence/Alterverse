using Alterverse.Characters;
namespace Alterverse.Audio
{
public readonly struct CombatSoundIdentity{public readonly float Pitch,Gain;public readonly string Character;public CombatSoundIdentity(float pitch,float gain,string character){Pitch=pitch;Gain=gain;Character=character;}}
public static class CombatSoundPalette
{
public static CombatSoundIdentity For(HeroId hero)=>hero switch{HeroId.Solaris=>new CombatSoundIdentity(1.05f,1.24f,"solar plasma lance, magma eruption and supernova collapse"),HeroId.Kryos=>new CombatSoundIdentity(0.90f,1.28f,"cryo halberd steel, glacial fracture and permafrost bastion"),HeroId.VoidKnight=>new CombatSoundIdentity(1f,1f,"two-handed void steel, harmonic fracture and frontal parry"),HeroId.Kaelon=>new CombatSoundIdentity(1f,1f,"massive geometric impact"),HeroId.Nyra=>new CombatSoundIdentity(1f,1f,"dry recorded rifle report"),HeroId.Elyra=>new CombatSoundIdentity(1f,1f,"impossible harmonic fracture"),HeroId.Mira=>new CombatSoundIdentity(1f,1f,"soft crystalline healing"),HeroId.Rook=>new CombatSoundIdentity(1f,1f,"salvaged brutal strike"),HeroId.Traveler=>new CombatSoundIdentity(1f,1f,"suction, fracture and short temporal echo"),HeroId.Nerok=>new CombatSoundIdentity(1f,1f,"anchor steel, hydraulic pressure and water surge"),_=>new CombatSoundIdentity(1f,1f,"fast fractured cut")};
}
}
