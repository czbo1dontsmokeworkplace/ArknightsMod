using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed partial class ExusiaiAmmoVendor
{
    protected override void BuildPages()
    {
        NPCShop[] shops=[new(Type,"Bullets"),new(Type,"Arrows"),new(Type,"Other"),new(Type,"Calamity"),new(Type,"Redemption")];
        HashSet<int> registered=[];
        void Add(Item item,int price,Unlock unlock,int page = -1, Func<bool> optional=null, bool reusable = false)
        {
            if (item.IsAir || (!item.consumable && !reusable) || item.ammo<=0 || item.ammo==AmmoID.Coin
                || !registered.Add(item.type)) return;
            int index=page >= 0 ? page : item.ammo==AmmoID.Bullet?0:item.ammo==AmmoID.Arrow?1:2;
            item.shopCustomPrice=Math.Max(price,item.value);
            shops[index].Add(item,new Condition(this.GetLocalization("ProgressGate"),() =>
                (!item.expert || Main.expertMode) && (!item.master || Main.masterMode) &&
                (optional?.Invoke() ?? Progress(unlock))));
        }

        foreach (var (name,price,gate) in Vanilla)
            if (ItemID.Search.TryGetId(name,out int id)) Add(new Item(id),price,gate);
        if (Mod.TryFind("ExusiaiVector_Ammo",out ModItem victor))
            Add(new Item(victor.Type),22,Unlock.Plantera);
        if (ModLoader.TryGetMod("CalamityMod",out var cal))
        {
            var cryogen=Calamity(cal,"cryogen");
            var plague=Calamity(cal,"plaguebringer goliath");
            var providence=Calamity(cal,"providence");
            var devourer=Calamity(cal,"devourer of gods");
            foreach (var (name,price,gate) in CalamityAmmo)
                if (cal.TryFind(name,out ModItem ammo)) Add(new Item(ammo.Type),price,gate,3,gate switch {
                    Unlock.Cryogen=>cryogen,Unlock.Plaguebringer=>plague,Unlock.Providence=>providence,Unlock.Devourer=>devourer,_=>null
                });
        }
        if (ModLoader.TryGetMod("Redemption",out var rede))
        {
            var thorn=Redemption(rede,"downedThorn");
            var janitor=Redemption(rede,"downedJanitor");
            var volt=Redemption(rede,"downedVolt");
            foreach (var (name,price,gate) in RedemptionAmmo)
                if (rede.TryFind(name,out ModItem ammo)) Add(new Item(ammo.Type),price,gate,4,gate switch {
                    Unlock.Thorn=>thorn,Unlock.Janitor=>janitor,Unlock.Volt=>volt,_=>null
                }, reusable: name == "EnergyPack");
        }
        foreach (var shop in shops) RegisterPage(shop);
    }
}
