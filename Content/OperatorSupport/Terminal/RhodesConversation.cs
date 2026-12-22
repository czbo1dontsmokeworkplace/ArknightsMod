using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePanel
{
    private static int talking, talkIndex;
    private static string line;
    private static bool offered;
    private static RhodesSmallTalk.Branch branch;
    private static CancellationTokenSource stop;
    private static Task<RhodesSmallTalk.Branch> pending;

    private static void ClearBranch()
    {
        stop?.Cancel();
        stop?.Dispose();
        stop = null;
        branch = null;
        pending = null;
        offered = false;
    }

    private static void EndConversation()
    {
        ClearBranch();
        choosingVoice = false;
        talking = 0;
        line = null;
    }

    internal static void Converse(int id)
    {
        var home = Main.LocalPlayer.GetModPlayer<RhodesHomePlayer>();
        if (!home.Meet(id)) return;
        Open(id);
        talkIndex = home.Day % 3;
        talking = id;
        Speak(home, 42);
    }

    private static void StartTalk(RhodesHomePlayer home)
    {
        ClearBranch();
        choosingVoice = false;
        RhodesVoice.Stop();
        stop = new CancellationTokenSource();
        string context = RhodesHomePlayer.Name(talking) + " / " + home.Context(talking) + " / " + home.Background(talking);
        pending = RhodesSmallTalk.Request(context, Terraria.Localization.Language.ActiveCulture.Name == "zh-Hans", stop.Token);
        line = Text("Thinking");
    }

    private static void StandingArt(int id, Rectangle box)
    {
        if (id is 61 or 62)
        {
            int type = id == 61 ? ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Kaltsit>()
                : ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Closure>();
            Main.instance.LoadNPC(type);
            Texture2D sprite = TextureAssets.Npc[type].Value;
            Rectangle src = sprite.Frame(1, Main.npcFrameCount[type], 0, 0);
            Main.spriteBatch.Draw(sprite, OperatorCatalog.FitPortrait(src.Width, src.Height, box), src, Color.White);
            return;
        }
        string path = id == -1 ? "ArknightsMod/Content/Items/Armor/Caster/Amiya/AmiyaDefault"
            : OperatorCatalog.TryGet(id, out var profile) ? profile.AppearancePath : null;
        if (path != null && ModContent.RequestIfExists<Texture2D>(path, out var art, AssetRequestMode.ImmediateLoad))
        {
            Texture2D image = art.Value;
            Main.spriteBatch.Draw(image, OperatorCatalog.FitPortrait(image.Width, image.Height, box), Color.White);
        }
        else Portrait(id, box);
    }

    private static bool Conversation(Frame f, RhodesHomePlayer home)
    {
        int id = talking;
        var l = f.L;
        Rectangle close = l.Box(W - 38, 4, 30, 28);
        if (!home.CanMeet(id) || f.Take(close)) { Close(); return true; }
        if (pending?.IsCompleted == true)
        {
            branch = pending.IsCompletedSuccessfully ? pending.Result : null;
            pending = null;
            if (branch == null)
            {
                branch = home.SmallTalk(id);
                line = Text("LocalOffline") + " " + branch.Line;
            }
            else line = branch.Line;
            RhodesVoice.ShowText(id, branch.Line);
        }
        OperatorTerminalPanel.DrawFrame(l.Bounds, l.Box(W - 30, 8, 16, 18), close.Contains(f.Pointer));
        f.Label(19, 7, 151, RhodesHomePlayer.Name(id), .94f, White);
        f.Label(175, 9, 365, home.Context(id), .74f, White);
        f.Label(548, 9, 158, Text(home.Trust(id) >= 3 ? "Favored" : "Trust", home.Trust(id)), .72f, White);
        Fill(l.Box(15, 43, 137, 185), Paper);
        StandingArt(id, l.Box(21, 49, 125, 173));
        if (f.Take(l.Box(15, 43, 137, 185)))
            Speak(home, home.Trust(id) >= 3 ? 36 : 34);

        if (choosingVoice) Topics(f, home);
        else DrawReply(f, home, id);

        if (f.Button(l.Box(165, 191, 96, 36), Text("CatchUp")))
        {
            Speak(home, 2 + talkIndex);
            talkIndex = (talkIndex + 1) % 3;
            string checkIn = home.CheckIn(id);
            var options = home.SmallTalk(id);
            branch = options with { ReplyA = checkIn + " " + options.ReplyA };
        }
        if (f.Button(l.Box(267, 191, 98, 36), Text("VoiceLines"), true, choosingVoice))
        {
            if (pending != null || offered) line = home.Dialogue(id);
            ClearBranch();
            choosingVoice = !choosingVoice;
        }
        bool resume = home.ErrandTarget == id;
        if (f.Button(l.Box(371, 191, 119, 36), Text(resume ? "HandOver" : offered ? "Accept" : "AskWork"),
            home.CanContinue(id), action: offered || resume))
        {
            bool advance = offered || resume;
            ClearBranch();
            choosingVoice = false;
            if (advance)
            {
                line = home.RunErrand(id);
                tracked = home.ErrandTarget;
            }
            else
            {
                offered = true;
                line = home.RequestLine(id);
            }
            RhodesVoice.ShowText(id, line);
        }
        if (f.Button(l.Box(496, 191, 115, 36), Text("Shop"))) Open(id);
        if (f.Button(l.Box(617, 191, 120, 36), Text("LocalAI"), pending == null)) StartTalk(home);
        if (f.Click && l.Bounds.Contains(f.Pointer)) f.Take(l.Bounds);
        return true;
    }

    private static void DrawReply(Frame f, RhodesHomePlayer home, int id)
    {
        var l = f.L;
        Fill(l.Box(165, 43, 572, 101), Color.White);
        Fill(l.Box(165, 43, 4, 101), Edge);
        f.Paragraph(182, 56, 539, line, Ink, 4);
        if (branch != null)
        {
            for (int i = 0; i < 2; i++)
                if (f.Button(l.Box(165 + i * 289, 151, 283, 31), i == 0 ? branch.A : branch.B))
                {
                    line = i == 0 ? branch.ReplyA : branch.ReplyB;
                    ClearBranch();
                    RhodesVoice.ShowText(id, line);
                    RhodesHomeResident.React(id);
                    break;
                }
        }
        else f.Label(169, 158, 562, offered ? Text("Confirm") : home.ErrandNote, .76f, Ink);
    }
}
