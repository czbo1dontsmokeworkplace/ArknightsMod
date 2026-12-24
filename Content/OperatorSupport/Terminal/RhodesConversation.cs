using System;
using ArknightsMod.Common.Configs;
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

    private static void ClearBranch()
    {
        EndChat();
        branch = null;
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

    // Use the exact form's portrait, not Identity (which can be shared by alters).
    private static string DialoguePortrait(int id)
    {
        const string folder = "ArknightsMod/Assets/RhodesPortraits/Elite2/";
        if (id == RhodesHomePlayer.Amiya) return folder + "Amiya";
        if (!OperatorCatalog.TryGet(id, out var profile)) return null;
        return folder + profile.NameKey[(profile.NameKey.LastIndexOf('.') + 1)..];
    }

    private static void DrawDialogueArt(int id, Rectangle box, RhodesDialogueArt style)
    {
        // Keep the supplied 200x200 canvases intact. Only trim transparent margins at draw time.
        if (style == RhodesDialogueArt.Portrait)
        {
            (string name, Rectangle source) = id switch
            {
                RhodesHomePlayer.Kaltsit => ("Kaltsit", new Rectangle(52, 42, 96, 106)),
                RhodesHomePlayer.Closure => ("Closure", new Rectangle(50, 48, 98, 100)),
                RhodesHomePlayer.Amiya => ("Amiya", new Rectangle(52, 0, 124, 148)),
                _ => (null, default(Rectangle))
            };
            if (name != null && ModContent.RequestIfExists<Texture2D>(
                "ArknightsMod/Assets/RhodesPortraits/Pixel/" + name, out var pixel, AssetRequestMode.ImmediateLoad))
            {
                Rectangle dest = OperatorCatalog.FitPortrait(source.Width, source.Height, box);
                dest.Y = box.Bottom - dest.Height - 1;
                Main.spriteBatch.Draw(pixel.Value, dest, source, Color.White);
                return;
            }
        }
        if (style == RhodesDialogueArt.Portrait && DialoguePortrait(id) is string portrait &&
            ModContent.RequestIfExists<Texture2D>(portrait, out var head, AssetRequestMode.ImmediateLoad))
        {
            Texture2D image = head.Value;
            Main.spriteBatch.Draw(image, OperatorCatalog.FitPortrait(image.Width, image.Height, box), Color.White);
            return;
        }
        if (id is RhodesHomePlayer.Kaltsit or RhodesHomePlayer.Closure)
        {
            int type = id == RhodesHomePlayer.Kaltsit ? ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Kaltsit>()
                : ModContent.NPCType<global::ArknightsMod.Content.NPCs.Friendly.Closure>();
            Main.instance.LoadNPC(type);
            Texture2D sprite = TextureAssets.Npc[type].Value;
            Rectangle src = sprite.Frame(1, Main.npcFrameCount[type], 0, 0);
            Main.spriteBatch.Draw(sprite, OperatorCatalog.FitPortrait(src.Width, src.Height, box), src, Color.White);
            return;
        }
        string path = id == RhodesHomePlayer.Amiya ? "ArknightsMod/Content/Items/Armor/Caster/Amiya/AmiyaDefault"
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
        OperatorTerminalPanel.DrawFrame(l.Bounds, close, close.Contains(f.Pointer));
        f.Label(19, 7, 151, RhodesHomePlayer.Name(id), .94f, White);
        f.Label(175, 9, 365, home.Context(id), .74f, White);
        f.Label(548, 9, 158, Text(home.Trust(id) >= 3 ? "Favored" : "Trust", home.Trust(id)), .72f, White);
        var settings = ModContent.GetInstance<RhodesVoiceConfig>();
        bool chatEnabled = settings.EnableDeepSeekChat;
        if (!chatEnabled && chatPage != ChatPage.Off) { ClearBranch(); line = home.Dialogue(id); }
        int portraitHeight = chatEnabled ? 141 : 185;
        Fill(l.Box(15, 43, 137, portraitHeight), Paper);
        DrawDialogueArt(id, l.Box(21, 49, 125, portraitHeight - 12), settings.DialogueArt);
        if (chatPage != ChatPage.Off)
        {
            ChatPanel(f, home);
            if (f.Click && l.Bounds.Contains(f.Pointer)) f.Take(l.Bounds);
            return true;
        }
        if (f.Take(l.Box(15, 43, 137, portraitHeight)))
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
            if (offered) line = home.Dialogue(id);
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
        if (f.Button(l.Box(496, 191, chatEnabled ? 115 : 241, 36), Text("Shop"))) Open(id);
        if (chatEnabled && f.Button(l.Box(15, 191, 137, 36), Text("AiKey"))) OpenChat(home, true);
        if (chatEnabled && f.Button(l.Box(617, 191, 120, 36), Text("AiChat"), action: true)) OpenChat(home, false);
        if (f.Click && l.Bounds.Contains(f.Pointer)) f.Take(l.Bounds);
        return true;
    }

    private static void DrawReply(Frame f, RhodesHomePlayer home, int id)
    {
        var l = f.L;
        Fill(l.Box(165, 43, 572, 101), Paper);
        Fill(l.Box(165, 43, 4, 101), RhodesUI.Cyan);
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
