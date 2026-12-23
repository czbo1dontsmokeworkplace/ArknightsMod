using System;
using Microsoft.Xna.Framework;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class RhodesHomePanel
{
    private const string FirstVoiceHint = "如不想收听干员台词可前往配置选项手动关闭";
    private static bool choosingVoice;
    private static readonly int[] Lines = [42, 33, 34, 10, 2, 3, 4, 36, 7, 8, 9];

    private static void Speak(RhodesHomePlayer home, int number)
    {
        ClearBranch();
        choosingVoice = false;
        line = RhodesVoice.Speak(talking, number, home) ?? home.Dialogue(talking);
        RhodesHomeResident.React(talking);
    }

    private static void Topics(Frame f, RhodesHomePlayer home)
    {
        for (int i = 0; i < Lines.Length; i++)
        {
            int number = Lines[i];
            int need = number switch { 36 or 7 => 3, 8 => 6, 9 => 9, _ => 0 };
            bool unlocked = home.Trust(talking) >= need;
            string title = Text("Voice" + number);
            if (!unlocked) title += Text("VoiceLocked", need);
            if (f.Button(f.L.Box(165 + 144 * (i % 4), 43 + 47 * (i / 4), 139, 42), title, unlocked))
                Speak(home, number);
        }
        if (f.Button(f.L.Box(597, 137, 139, 42), Text("VoiceBack"), action: true))
            choosingVoice = false;
    }

    // Divide long lines at punctuation. The source captions have line durations,
    // not per-word timestamps. Page time is proportional to the text on that page.
    private static string SpeechPage(string full, int elapsed, int duration)
    {
        const int limit = 21;
        if (full.Length <= limit) return full;
        int progress = (int)Math.Clamp((long)elapsed * full.Length / Math.Max(1, duration), 0, full.Length - 1);
        int start = 0;
        while (full.Length - start > limit)
        {
            int end = start + limit;
            for (int i = end; i >= start + 10; i--)
                if ("，。！？、；……,.!?".Contains(full[i - 1])) { end = i; break; }
            if (progress < end) return full[start..end];
            start = end;
        }
        return full[start..];
    }

    private static void DrawSpeech(Layout l)
    {
        if (OperatorPanelClock.Now < Main.LocalPlayer.GetModPlayer<RhodesHomePlayer>().VoiceHintUntil)
        {
            const int margin = 14;
            int available = opened ? l.Bounds.X - margin - 6 : l.Width - margin * 2;
            int bottom = l.Height - (opened ? margin : 100);
            if (available < 195) { available = l.Width - 2 * margin; bottom = l.Bounds.Top - 8; }
            bool wrap = available < 352;
            var box = new Rectangle(margin, Math.Max(0, bottom - (wrap ? 58 : 35)),
                Math.Min(available, wrap ? 215 : 352), wrap ? 58 : 35);
            Fill(box, RhodesUI.Well * .93f);
            Fill(new Rectangle(box.X, box.Y, 3, box.Height), RhodesUI.Cyan);
            FitText(new Vector2(box.X + 10, box.Y + 7), wrap ? FirstVoiceHint[..9] : FirstVoiceHint, .8f, box.Width - 18, White);
            if (wrap) FitText(new Vector2(box.X + 10, box.Y + 30), FirstVoiceHint[9..], .8f, box.Width - 18, White);
        }

        string full = RhodesVoice.Subtitle;
        if (string.IsNullOrEmpty(full) || RhodesVoice.Speaker == 0) return;
        Vector2 at = Vector2.Transform(RhodesVoice.SpeakerTop - Main.screenPosition,
            Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;
        if (at.X < 0 || at.X > l.Width || at.Y < 0 || at.Y > l.Height) return;
        string part = SpeechPage(full, RhodesVoice.Elapsed, RhodesVoice.Duration);
        float width = FontAssets.MouseText.Value.MeasureString(part).X * .83f;
        int w = Math.Min((int)MathF.Ceiling(width) + 22, l.Width - 12);
        int x = Math.Clamp((int)at.X - w / 2, 6, l.Width - w - 6);
        int y = Math.Max(4, (int)at.Y - 51);
        var boxText = new Rectangle(x, y, w, 32);
        Rectangle terminal = OperatorTerminalPanel.OpenBounds;
        if (boxText.Intersects(terminal))
        {
            y = terminal.Top >= 40 ? terminal.Top - 40 : Math.Min(l.Height - 32, terminal.Bottom + 4);
            boxText.Y = y;
        }
        RhodesUI.Surface(boxText, RhodesUI.Well, RhodesUI.Line);
        Center(boxText, part, .83f, White);
        for (int i = 0; i < 5; i++)
            Fill(new Rectangle((int)at.X - 4 + i, y + 32 + i, 9 - 2 * i, 1), RhodesUI.Well * .87f);
    }
}
