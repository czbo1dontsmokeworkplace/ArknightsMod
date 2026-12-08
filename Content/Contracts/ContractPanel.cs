
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ArknightsMod.Content.NPCs.Friendly;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractPanel : ModSystem
{
    private static bool open, abandon, left, right;
    private static int tags;
    private static Color Amber => new(255, 186, 90);
    private static Color Muted => new(170, 188, 205);
    private static Texture2D icons;
    internal static bool Open => open;
    private static Rectangle area;
    private static float k;

    internal static void OpenFromWisadel(NPC npc)
    {
        if (Main.dedServ || !Main.LocalPlayer.active || Main.LocalPlayer.dead ||
            npc is not { active: true, ModNPC: Wisadel } || Main.LocalPlayer.talkNPC != npc.whoAmI)
            return;
        Main.CloseNPCChatOrSign();
        open = true;
        abandon = false;
        int filed = Main.LocalPlayer.GetModPlayer<ContractFieldOffice>().FiledPlan;
        tags = filed >= 0 ? filed : 0;
        Main.playerInventory = false;
        SoundEngine.PlaySound(SoundID.MenuOpen);
    }
    internal static void Close() { open = abandon = false; tags = 0; }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int layer = layers.FindIndex(x => x.Name == "Vanilla: Mouse Text");
        if (layer < 0) layer = layers.Count;
        layers.Insert(layer, new LegacyGameInterfaceLayer("ArknightsMod: Contingency Contract", Draw, InterfaceScaleType.UI));
    }

    private static Texture2D Art(string name) => ModContent.Request<Texture2D>("ArknightsMod/Content/Contracts/" + name, AssetRequestMode.ImmediateLoad).Value;

    private static bool Draw()
    {
        if (Main.gameMenu || Main.dedServ) return true;
        if (open && (Main.playerInventory || (Main.keyState.IsKeyDown(Keys.Escape) && Main.oldKeyState.IsKeyUp(Keys.Escape)))) open = false;
        if (!open) return true;
        var p = Main.LocalPlayer;
        if (!p.active || p.dead) { open = false; return true; }
        float sw = Main.screenWidth / Main.UIScale, sh = Main.screenHeight / Main.UIScale;
        k = MathHelper.Clamp(Math.Min((sw - 26f) / 760f, (sh - 28f) / 500f), .31f, 1f);
        area = new Rectangle((int)((sw - 760 * k) * .5f), (int)((sh - 500 * k) * .5f), (int)(760 * k), (int)(500 * k));
        left = Main.mouseLeft && Main.mouseLeftRelease;
        right = Main.mouseRight && Main.mouseRightRelease;
        if (area.Contains(Main.MouseScreen.ToPoint())) p.mouseInterface = true;
        icons ??= Art("ContractIcons");

        Box(0,0,760,500,new Color(15,25,36));
        Box(0,0,760,4,Amber);
        Text(18,12,ContractRules.Text("Title"),1.12f,Color.White);
        Text(18,41,ContractRules.Text("Heading"),.67f,Muted);
        if (Button(708,13,36,34,"×",false,.9f)) { open = false; return true; }
        int stage = ContractRun.Active ? ContractRun.Stage : ContractRules.Stage();
        var account = p.GetModPlayer<ContractAccount>();
        for (int i = 0; i < ContractRules.Stages; i++)
        {
            int x = 15 + 184 * i;
            Box(x,68,176,48,i == stage ? new Color(72,50,32) : new Color(33,46,61));
            if (i == stage) Box(x,114,176,2,Amber);
            Text(x+8,74,ContractRules.Text("Stage"+i),.80f,i == stage ? Color.White : Muted,160);
            Text(x+8,95,ContractRules.Text("StageWaves",ContractRules.Waves(i)),.65f,i == stage ? Amber : Muted,160);
        }

        for (int i = 0; i < ContractRules.Groups; i++)
        {
            int rank = ContractRules.Level(tags,i), x = 15 + i%2*368, y=128+i/2*61;
            bool hover = Rect(x,y,359,54).Contains(Main.MouseScreen.ToPoint());
            Box(x,y,359,54,rank > 0 ? new Color(55,43,34) : new Color(27,41,54));
            Box(x,y,3,54,rank > 0 ? Amber : new Color(55,85,105));
            if (hover) Box(x+3,y,356,1,Muted);
            Main.spriteBatch.Draw(icons,Rect(x+9,y+9,33,33),new Rectangle(i*32,0,32,32),rank > 0 ? Color.White : Muted);
            Text(x+51,y+5,ContractRules.Text("Tag"+i),.82f,Color.White,250);
            Text(x+51,y+29,ContractRules.Text("Tag"+i+"Tier"+rank),.64f,Muted,290);
            Text(x+311,y+6,rank == 0 ? "·" : "+"+rank,.90f,rank>0 ? Amber : Muted);
            if (!ContractRun.Active && hover && (left || right))
            { tags = ContractRules.Cycle(tags,i,right ? -1 : 1); Consume(); }
        }

        int risk = ContractRules.Score(tags);
        int cap = ContractProgression.Cap(p);
        int gold = ContractRules.CoinGold(stage,risk,0);
        int bonus = ContractRules.CoinGold(stage,risk,1)-gold;
        Text(15,317,ContractRules.Text("Preview",risk,gold,bonus,ContractRules.Relics(risk)),.83f,Amber,725);
        Box(15,343,730,54,new Color(26,41,54));
        Text(24,348,ContractRules.Text("Tier",stage+1),.69f,Muted,136);
        Text(24,369,ContractRules.Text(account.DefenseBest[stage]>0?"Best":"NotCleared",account.DefenseBest[stage]-1),.62f,Muted,134);
        string hovered = string.Empty;
        var pool = ContractRules.Collectibles(stage);
        for (int i = 0; i < pool.Length; i++)
        {
            int x = 167 + 65*i;
            var bounds = Rect(x,348,49,42);
            bool on = bounds.Contains(Main.MouseScreen.ToPoint());
            Box(x,348,49,42,on ? new Color(97,68,44) : new Color(43,58,73));
            Main.instance.LoadItem(pool[i].Type);
            var art = TextureAssets.Item[pool[i].Type].Value;
            float scale = Math.Min(31f / art.Width, 31f / art.Height) * k;
            Main.spriteBatch.Draw(art,bounds.Center.ToVector2(),null,Color.White,0,art.Size()*.5f,scale,SpriteEffects.None,0);
            if (on) hovered = Lang.GetItemNameValue(pool[i].Type);
        }
        if (!string.IsNullOrEmpty(hovered)) Text(17,400,hovered,.68f,Color.White,510);
        else Text(17,400,ContractRules.Text("PoolHelp"),.68f,Muted,510);
        bool active = ContractRun.Active;
        Text(17,423,ContractProgression.Status(p),.69f,Muted,501);
        string blocked = ContractRun.BlockReason(p,tags);
        string status = active ? (abandon ? "CancelConfirm" : "ActiveHelp") :
            Main.netMode != Terraria.ID.NetmodeID.SinglePlayer ? "SinglePlayer" :
            Main.GameMode == Terraria.ID.GameModeID.Creative ? "Journey" :
            risk > cap ? "RankLocked" : blocked is null ? "DeployReady" : blocked;
        Text(17,453,ContractRules.Text(status, ContractFieldOffice.Hotkey),.64f,Muted,501);
        if (Button(529,417,216,61,ContractRules.Text(active ? (abandon ? "Confirm" : "Cancel") :
            blocked is null ? "Start" : "File"),active ? abandon : risk <= cap,.92f))
        {
            if (active)
            {
                if (abandon) { ContractRun.Stop("Abandon"); abandon=false; }
                else abandon=true;
            }
            else if (p.GetModPlayer<ContractFieldOffice>().File(tags))
            {
                if (blocked is null) p.GetModPlayer<ContractFieldOffice>().TryDeploy();
                else Main.NewText(ContractRules.Text("Filed", ContractFieldOffice.Hotkey), Amber);
                open = false;
            }
        }
        return true;
    }

    private static void Consume()
    {
        left=right=false;
        Main.mouseLeftRelease=Main.mouseRightRelease=false;
        SoundEngine.PlaySound(SoundID.MenuTick);
    }
    private static bool Button(int x,int y,int w,int h,string label,bool highlight,float size=.80f)
    {
        bool hover=Rect(x,y,w,h).Contains(Main.MouseScreen.ToPoint());
        Box(x,y,w,h,highlight ? new Color(87,55,33) : new Color(38,53,68));
        Box(x,y+h-2,w,2,highlight ? Amber : hover ? Muted : new Color(64,82,101));
        float fit=Math.Min(size,(w-11f)/Math.Max(1f,FontAssets.MouseText.Value.MeasureString(label).X));
        Utils.DrawBorderString(Main.spriteBatch,label,new Vector2(area.X+(x+w*.5f)*k,area.Y+(y+h*.5f)*k),Color.White,fit*k,.5f,.5f);
        if (!left||!hover)return false;
        Consume();return true;
    }
    private static Rectangle Rect(int x,int y,int w,int h) => new(area.X+(int)(x*k), area.Y+(int)(y*k),Math.Max(1,(int)(w*k)),Math.Max(1,(int)(h*k)));
    private static void Box(int x,int y,int w,int h,Color paint)=>
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,Rect(x,y,w,h),new Rectangle(0,0,1,1),paint);
    private static void Text(int x,int y,string text,float scale,Color tint,int width=500)
    {
        scale=Math.Min(scale,width/Math.Max(1f,FontAssets.MouseText.Value.MeasureString(text).X));
        Utils.DrawBorderString(Main.spriteBatch,text,new Vector2(area.X+x*k,area.Y+y*k),tint,scale*k);
    }
    public override void Unload() { icons=null; Close(); }
}

