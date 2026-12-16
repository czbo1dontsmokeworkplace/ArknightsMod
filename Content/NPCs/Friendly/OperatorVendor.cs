using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public abstract class OperatorVendor : ModNPC
{
    // Registration runs on the sample. Only the selected page belongs to the live NPC.
    private readonly List<string> pages = new();
    private int index;
    private List<string> Pages => ((OperatorVendor)NPCLoader.GetNPC(Type)).pages;
    internal int PageCount => Pages.Count;
    internal string CurrentShop => Pages[index];
    internal string CurrentLabel => this.GetLocalizedValue("Shops." + CurrentShop);
    internal void TurnPage(int step) => index = (index + step + PageCount) % PageCount;

    public sealed override void AddShops()
    {
        pages.Clear();
        BuildPages();
    }

    protected abstract void BuildPages();

    protected void RegisterPage(NPCShop shop)
    {
        int count = shop.Entries.Count();
        if (count == 0) return;
        if (count > 40) throw new InvalidOperationException(shop.FullName + " exceeds 40 slots");
        if (count == 40) shop.AllowFillingLastSlot();
        NPCShopDatabase.NoPylons.Add(shop.FullName);
        shop.Register();
        pages.Add(shop.Name);
    }

    public sealed override void SetChatButtons(ref string button, ref string button2)
    {
        button = CurrentLabel;
        button2 = this.GetLocalizedValue("NextShop");
    }

    protected virtual string ShopGreeting => this.GetLocalization("ShopChanged").Format(CurrentLabel);

    public sealed override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton) shop = CurrentShop;
        else if (!Main.dedServ)
        {
            TurnPage(1);
            Main.npcChatText = ShopGreeting;
        }
    }

    internal static Func<bool> Calamity(Mod mod, string boss) => () =>
    {
        try { return mod.Call("GetBossDowned", boss) is true; }
        catch (Exception) { return false; }
    };

    protected static Func<bool> Redemption(Mod mod, string flag)
    {
        var field = mod.Code?.GetType("Redemption.Globals.RedeBossDowned")?
            .GetField(flag, BindingFlags.Static | BindingFlags.Public);
        return () => field?.FieldType == typeof(bool) && field.GetValue(null) is true;
    }
}
