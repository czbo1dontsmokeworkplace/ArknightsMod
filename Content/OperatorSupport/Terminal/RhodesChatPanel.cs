using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using ReLogic.OS;
using Terraria;
using Terraria.GameInput;
using Terraria.Localization;
using DeepKey = ArknightsMod.Content.OperatorSupport.RhodesDeepSeekKey;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePanel
{
    private enum ChatPage { Off, Key, Chat }
    private static ChatPage chatPage;
    private static readonly Queue<RhodesSmallTalk.Turn> turns = new();
    private static Task<RhodesSmallTalk.Result> pending;
    private static CancellationTokenSource stop;
    private static bool testing, typing, preset;
    private static string keyDraft = "", message = "", status;

    private static void EndChat()
    {
        stop?.Cancel();
        stop?.Dispose();
        stop = null;
        pending = null;
        chatPage = ChatPage.Off;
        typing = testing = preset = false;
        keyDraft = message = "";
        status = null;
        turns.Clear();
    }

    private static void OpenChat(RhodesHomePlayer home, bool settings)
    {
        ClearBranch();
        choosingVoice = false;
        RhodesVoice.Stop();
        chatPage = ChatPage.Key;
        line = home.Dialogue(talking);
        if (DeepKey.HasKey && !settings)
        {
            chatPage = ChatPage.Chat;
            BeginChat(home, false);
        }
    }

    private static void BeginChat(RhodesHomePlayer home, bool test)
    {
        if (pending != null || !home.CanMeet(talking)) return;
        typing = false;
        string key = keyDraft.Length == 0 ? DeepKey.Current : keyDraft;
        if (!RhodesSmallTalk.ValidKey(key)) { status = "AiBadKey"; return; }
        string question = message.Trim();
        if (RhodesSmallTalk.LooksSecret(question)) { message = ""; status = "AiSecret"; return; }
        stop = new CancellationTokenSource();
        testing = test;
        status = test ? "AiTesting" : "Thinking";
        if (test)
        {
            pending = RhodesSmallTalk.Test(key, stop.Token);
            return;
        }
        preset = false;
        branch = null;
        RhodesVoice.Stop();
        string context = $"{RhodesHomePlayer.Name(talking)} / {home.Context(talking)} / {home.Background(talking)} / Trust {home.Trust(talking)}/10";
        pending = RhodesSmallTalk.Request(key, context, Language.ActiveCulture.Name == "zh-Hans",
            turns.ToArray(), question, stop.Token);
    }

    private static void RememberTurn(string question)
    {
        if (turns.Count >= 4) turns.Dequeue();
        turns.Enqueue(new(question, line));
    }

    // Consume results only in the same open interaction, on the main thread.
    private static void FinishChat(RhodesHomePlayer home)
    {
        if (pending?.IsCompleted != true) return;
        var result = pending.IsCompletedSuccessfully ? pending.Result : new RhodesSmallTalk.Result(Error: "AiNetwork");
        pending = null;
        stop.Dispose();
        stop = null;
        status = result.Error;
        if (status != null)
        {
            if (chatPage == ChatPage.Chat)
            {
                preset = true;
                branch = home.SmallTalk(talking);
                line = branch.Line;
                RhodesVoice.ShowText(talking, line);
            }
            return;
        }
        if (keyDraft.Length != 0) DeepKey.Remember(keyDraft);
        keyDraft = "";
        if (testing)
        {
            status = DeepKey.SessionOnly ? "AiSession" : "AiConnected";
            return;
        }
        chatPage = ChatPage.Chat;
        branch = result.Dialogue;
        line = branch.Line;
        RememberTurn(message.Trim());
        message = "";
        RhodesVoice.ShowText(talking, line);
        RhodesHomeResident.React(talking);
    }

    private static void ChatPanel(Frame f, RhodesHomePlayer home)
    {
        FinishChat(home);
        var l = f.L;
        if (f.Button(l.Box(15, 191, 137, 36), Text(pending == null ? "VoiceBack" : "AiCancel")))
        {
            ClearBranch();
            line = home.Dialogue(talking);
            return;
        }
        if (chatPage == ChatPage.Key) { DrawKey(f, home); return; }

        Fill(l.Box(165, 43, 572, 101), Paper);
        Fill(l.Box(165, 43, 4, 101), RhodesUI.Cyan);
        f.Label(180, 49, 540, status == null ? Text(DeepKey.SessionOnly ? "AiSession" : "AiLive")
            : Text(status) + (preset ? Text("AiFallback") : ""), .68f, RhodesUI.Cyan);
        f.Paragraph(180, 72, 540, line, Ink, 3);
        if (branch != null)
        {
            for (int i = 0; i < 2; ++i)
            {
                string question = i == 0 ? branch.A : branch.B;
                if (!f.Button(l.Box(165 + i * 289, 151, 283, 31), question)) continue;
                line = i == 0 ? branch.ReplyA : branch.ReplyB;
                if (!preset) RememberTurn(question);
                branch = null;
                typing = false;
                RhodesVoice.ShowText(talking, line);
                RhodesHomeResident.React(talking);
                break;
            }
        }
        else if (pending == null)
        {
            if (f.Button(l.Box(165, 151, 283, 31), Text("AiNext"))) { message = ""; BeginChat(home, false); }
            if (f.Button(l.Box(454, 151, 283, 31), Text("AiKey"))) { OpenChat(home, true); return; }
        }
        bool enter = ChatInput(f, l.Box(165, 191, 459, 36), false);
        if (f.Button(l.Box(630, 191, 107, 36), Text("AiSend"), pending == null && !string.IsNullOrWhiteSpace(message), action: true)
            || enter && !string.IsNullOrWhiteSpace(message)) BeginChat(home, false);
    }

    private static void DrawKey(Frame f, RhodesHomePlayer home)
    {
        var l = f.L;
        Fill(l.Box(165, 43, 572, 141), Paper);
        f.Label(178, 49, 539, Text("AiTitle"), .85f, RhodesUI.Cyan);
        f.Label(178, 75, 539, Text("AiDisclosure"), .73f, Ink);
        f.Label(178, 97, 539, Text(status ?? (DeepKey.Unreadable ? "AiReadFailed" : DeepKey.SessionOnly
            || !OperatingSystem.IsWindows() ? "AiSession" : DeepKey.HasKey ? "AiSaved" : "AiPrivacy")), .72f, Muted);
        bool enter = ChatInput(f, l.Box(177, 126, 401, 43), true);
        if (f.Button(l.Box(584, 126, 140, 43), Text("AiPaste"), pending == null))
        {
            try
            {
                string value = Platform.Get<IClipboard>().Value?.Trim();
                keyDraft = RhodesSmallTalk.ValidKey(value) ? value : "";
                status = keyDraft.Length == 0 ? "AiBadKey" : "AiReady";
            }
            catch (Exception) { status = "AiPasteFailed"; }
        }
        bool available = pending == null && status != "AiBadKey" && status != "AiPasteFailed" &&
            (keyDraft.Length != 0 || DeepKey.HasKey);
        if (f.Button(l.Box(165, 191, 175, 36), Text("AiForget"), pending == null &&
            (DeepKey.HasKey || DeepKey.Unreadable || keyDraft.Length > 0)))
        {
            keyDraft = "";
            status = DeepKey.Forget() ? "AiForgotten" : "AiDeleteFailed";
            return;
        }
        if (f.Button(l.Box(346, 191, 170, 36), Text("AiTest"), available)) BeginChat(home, true);
        if (f.Button(l.Box(522, 191, 215, 36), Text("AiStart"), available, action: true) || enter && available)
            BeginChat(home, false);
    }

    private static bool ChatInput(Frame f, Rectangle field, bool secret)
    {
        if (f.Click)
        {
            typing = pending == null && f.Take(field);
            if (typing) Main.clrInput();
        }
        bool enter = false;
        ref string draft = ref (secret ? ref keyDraft : ref message);
        if (typing && pending == null)
        {
            PlayerInput.WritingText = true;
            if (!secret) Main.instance.HandleIME();
            string next = Main.GetInputText(draft);
            if (next != draft)
            {
                if (secret)
                {
                    draft = next.Trim();
                    status = draft.Length == 0 || RhodesSmallTalk.ValidKey(draft) ? null : "AiBadKey";
                    if (draft.Length > 256) draft = "";
                }
                else if (RhodesSmallTalk.LooksSecret(next))
                {
                    draft = "";
                    status = "AiSecret";
                }
                else
                {
                    if (status == "AiSecret") status = null;
                    draft = next.Length > 120 ? next[..120] : next;
                }
            }
            enter = Main.inputTextEnter;
        }
        RhodesUI.Surface(field, RhodesUI.Well, typing ? RhodesUI.Cyan : Rule);
        string visible = secret ? new string('*', Math.Min(24, draft.Length)) : draft;
        if (typing) visible += "|";
        if (visible.Length == 0) visible = Text(!secret ? "AiMessage" : DeepKey.HasKey ? "AiReplace" : "AiPlaceholder");
        FitText(new Vector2(field.X + 10 * f.L.Scale, field.Center.Y - 10 * f.L.Scale), visible,
            .75f * f.L.Scale, field.Width - 20 * f.L.Scale, typing ? Ink : Muted);
        return enter;
    }
}
