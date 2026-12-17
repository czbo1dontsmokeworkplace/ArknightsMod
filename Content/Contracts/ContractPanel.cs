
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ArknightsMod.Content.OperatorSupport;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Contracts;

public sealed class ContractPanel : ModSystem
{
    private static bool abandon, left, right;
    private static Point pointer;
    private static int tags;
    private static Color Amber => new(255, 186, 90);
    private static Color Muted => new(170, 188, 205);
    private static Texture2D icons;
    private static Rectangle area;
    private static float k;

    internal static void ResetDraft(Player player)
    {
        abandon = false;
        int filed = player.GetModPlayer<ContractFieldOffice>().FiledPlan;
        tags = filed >= 0 ? filed : 0;
    }

    internal static void Close() => OperatorTerminalPanel.CloseContractPage();

    private static Texture2D Art(string name) => ModContent.Request<Texture2D>("ArknightsMod/Content/Contracts/" + name, AssetRequestMode.ImmediateLoad).Value;

    // The terminal closes on deployment, early wave start or withdrawal.
    internal static bool DrawEmbedded(Rectangle container, float zoom, Point mouse, bool pressed, bool alternate)
    {
        var p = Main.LocalPlayer;
        area = container;
        k = zoom;
        left = pressed;
        right = alternate;
        pointer = mouse;
        icons ??= Art("ContractIcons");

        Box(0,0,760,500,new Color(15,25,36));
        Box(0,0,760,4,Amber);
        Text(18,12,ContractRules.Text("Title"),1.12f,Color.White);
        Text(18,41,ContractRules.Text("Heading"),.67f,Muted);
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
            bool hover = Rect(x,y,359,54).Contains(pointer);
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
            bool on = bounds.Contains(pointer);
            Box(x,348,49,42,on ? new Color(97,68,44) : new Color(43,58,73));
            Main.instance.LoadItem(pool[i].Type);
            var art = TextureAssets.Item[pool[i].Type].Value;
            float scale = Math.Min(31f / art.Width, 31f / art.Height) * k;
            Main.spriteBatch.Draw(art,bounds.Center.ToVector2(),null,Color.White,0,art.Size()*.5f,scale,SpriteEffects.None,0);
            if (on) hovered = Lang.GetItemNameValue(pool[i].Type);
        }
        if (!string.IsNullOrEmpty(hovered)) Text(17,400,hovered,.68f,Color.White,510);
        else Text(17,400,ContractRules.Text("PoolHelp"),.68f,Muted,510);
        if (ContractRun.Active) return DrawWaveControls(p);
        Text(17,423,ContractProgression.Status(p),.69f,Muted,501);
        string blocked = ContractRun.BlockReason(p,tags);
        string status = Main.netMode != NetmodeID.SinglePlayer ? "SinglePlayer" :
            Main.GameMode == Terraria.ID.GameModeID.Creative ? "Journey" :
            risk > cap ? "RankLocked" : blocked is null ? "DeployReady" : blocked;
        Text(17,453,ContractRules.Text(status, ContractFieldOffice.Hotkey),.64f,Muted,501);
        if (Button(529,417,216,61,ContractRules.Text(blocked is null ? "Start" : "File"),risk <= cap,.92f)
            && p.GetModPlayer<ContractFieldOffice>().File(tags))
        {
            if (blocked is null)
            {
                Main.playerInventory = false;
                if (p.GetModPlayer<ContractFieldOffice>().TryDeploy()) return true;
                Main.playerInventory = true;
            }
            else Main.NewText(ContractRules.Text("Filed", ContractFieldOffice.Hotkey), Amber);
        }
        return false;
    }

    private static bool DrawWaveControls(Player player)
    {
        bool preparing = ContractRun.BreakTicks > 0;
        int waves = ContractRules.Waves(ContractRun.Stage);
        string progress = preparing
            ? ContractRules.Text("PreparingWave", ContractRun.Wave + 1, waves, ContractRun.RemainingSeconds)
            : ContractRules.Text("WaveProgress", ContractRun.Wave, waves, ContractRun.Cleared,
                ContractRun.Planned, ContractVanillaProgress.Clock);

        // Keep withdrawal fixed on the right, away from the early-start button.
        bool offerStart = preparing && !abandon && ContractRun.BreakTicks > 60;
        int x = offerStart ? 235 : 17;
        Text(x,423,progress,.83f,!preparing && ContractRun.RemainingSeconds <= 30
            ? new Color(255,129,96) : Amber,518-x);
        Text(x,453,ContractRules.Text(abandon ? "CancelConfirm" : "ActiveHelp"),.66f,Muted,518-x);
        if (offerStart && Button(17,424,198,54,ContractRules.Text("StartEarly"),true,.90f)
            && ContractRun.TryStartEarly(player))
        {
            Main.playerInventory = false; // Also unpause worlds using auto-pause.
            return true;
        }
        if (!Button(529,417,216,61,ContractRules.Text(abandon ? "Confirm" : "Cancel"),abandon,.92f))
        {
            if (left || right) abandon = false;
            return false;
        }
        if (!abandon) { abandon = true; return false; }
        abandon = false;
        Main.playerInventory = false;
        ContractRun.Stop("Abandon");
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
        bool hover=Rect(x,y,w,h).Contains(pointer);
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
    public override void Unload() { icons=null; abandon=false; tags=0; }
}

