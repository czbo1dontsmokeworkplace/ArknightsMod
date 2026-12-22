using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ArknightsMod.Common.Configs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using NVorbis;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// One operator bank in memory, one line playing at a time. GetFileBytes runs on the
// game thread. The decoder only sees an immutable slice of the selected Ogg.
internal static class RhodesVoice
{
    private sealed record Clip(string Text, byte[] Bank, int Offset, int Length);
    private static Dictionary<int, Clip> clips;
    private static int bankOwner;
    private static CancellationTokenSource cancel;
    private static Task<byte[]> pending;
    private static SoundEffect sound;
    private static SoundEffectInstance voice;
    private static string subtitle;
    internal static int Speaker { get; private set; }
    internal static Vector2 SpeakerTop { get; private set; }
    private static float Gain(float pixels)
    {
        float t = MathHelper.Clamp((pixels - 7f * 16) / (21f * 16), 0, 1);
        return 1 - t * t * (3 - 2 * t);
    }

    private static NPC FindSpeaker()
    {
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is RhodesHomeResident { Configured: true } speaker && speaker.OperatorId == Speaker)
                return npc;
        return null;
    }
    private static long started;
    private static int duration;
    private const int Rate = 32000;
    private static bool Enabled => ModContent.GetInstance<RhodesVoiceConfig>().EnableOperatorVoice
        && Main.soundVolume > 0 && !Main.dedServ;
    internal static bool Playing => voice is { State: SoundState.Playing };
    internal static int Elapsed => (int)(OperatorPanelClock.Now - started);
    internal static string Subtitle => subtitle;
    internal static int Duration => duration;

    private static Dictionary<int, Clip> ReadBank(int id)
    {
        string name = id == RhodesHomePlayer.Amiya ? "Amiya" :
            OperatorCatalog.TryGet(id, out var profile) ? profile.NameKey.Split('.')[^1] : null;
        if (name == null) throw new InvalidDataException("Missing roster entry.");
        var bytes = ModContent.GetInstance<RhodesHomePanel>().Mod.GetFileBytes($"Assets/RhodesVoice/ja/{name}.voice");
        using var input = new MemoryStream(bytes, false);
        using var reader = new BinaryReader(input, Encoding.UTF8);
        if (reader.ReadUInt32() != 0x31305652 || reader.ReadInt32() != id)
            throw new InvalidDataException("Mismatched operator voice bank.");
        var result = new Dictionary<int, Clip>(11);
        while (input.Position < input.Length)
        {
            int number = reader.ReadByte();
            string text = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadUInt16()));
            int size = reader.ReadInt32();
            if (size < 64 || size > input.Length - input.Position || string.IsNullOrWhiteSpace(text))
                throw new InvalidDataException("Incomplete voice line.");
            result.Add(number, new Clip(text, bytes, (int)input.Position, size));
            input.Position += size;
        }
        return result;
    }

    private static byte[] Decode(Clip clip, CancellationToken token)
    {
        using var data = new MemoryStream(clip.Bank, clip.Offset, clip.Length, false);
        using var decoder = new VorbisReader(data, false);
        long samples = decoder.TotalSamples;
        if (decoder.Channels != 1 || decoder.SampleRate != Rate || samples < 1 || samples > Rate * 90)
            throw new InvalidDataException("Unexpected voice format.");
        var pcm = new byte[samples * 2];
        float[] block = new float[4096];
        int used = 0;
        while (used < samples)
        {
            token.ThrowIfCancellationRequested();
            int count = decoder.ReadSamples(block, 0, Math.Min(block.Length, (int)samples - used));
            if (count == 0) break;
            for (int i = 0; i < count; i++)
            {
                int sample = (int)(Math.Clamp(block[i], -1f, 1f) * 32767f);
                pcm[used * 2] = (byte)sample;
                pcm[used * 2 + 1] = (byte)(sample >> 8);
                used++;
            }
        }
        if (used != samples) throw new InvalidDataException("Truncated voice line.");
        return pcm;
    }

    // Called only by an intentional interaction in the conversation panel.
    internal static string Speak(int id, int number, RhodesHomePlayer home)
    {
        if (!home.CanMeet(id)) return null;
        try
        {
            if (bankOwner != id || clips == null)
            {
                clips = ReadBank(id);
                bankOwner = id;
            }
            if (!clips.TryGetValue(number, out var clip)) return null;
            ShowText(id, clip.Text);
            if (Enabled)
            {
                cancel = new CancellationTokenSource();
                var token = cancel.Token;
                pending = Task.Run(() => Decode(clip, token), token);
                // Observe failure even if a later click cancels this line first.
                _ = pending.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            }
            return clip.Text;
        }
        catch (Exception ex)
        {
            Warn(ex);
            return null;
        }
    }

    private static void Warn(Exception ex) =>
        ModContent.GetInstance<RhodesHomePanel>().Mod.Logger.Warn($"Landship voice unavailable: {ex.Message}");

    internal static void ShowText(int id, string text)
    {
        Stop();
        Speaker = id;
        subtitle = text;
        started = OperatorPanelClock.Now;
        duration = Math.Clamp(text.Length * 180, 2300, 18000);
    }

    // Never initiate a line here. Commit only the current interaction's decoder result.
    internal static void Update()
    {
        if (Speaker == 0) return;
        if (Main.gameMenu || Main.dedServ || Main.LocalPlayer is not { active: true, dead: false } player ||
            !RhodesIslandShip.AboardLandship || InnoVault.Scenarios.ScenarioDirector.IsTraveling ||
            FindSpeaker() is not NPC npc)
        {
            Stop();
            return;
        }
        SpeakerTop = npc.Top;
        float gain = Gain(player.Distance(npc.Center));
        if (gain <= 0f) { Stop(); return; }
        float volume = gain * Main.soundVolume;
        if (!Enabled && (voice != null || pending != null)) StopAudio();
        if (pending?.IsCompleted == true)
        {
            var task = pending;
            pending = null;
            try
            {
                byte[] pcm = task.GetAwaiter().GetResult();
                sound = new SoundEffect(pcm, Rate, AudioChannels.Mono);
                voice = sound.CreateInstance();
                voice.Volume = volume;
                voice.Play();
                if (Playing)
                {
                    started = OperatorPanelClock.Now;
                    duration = Math.Max(1200, (int)sound.Duration.TotalMilliseconds);
                    player.GetModPlayer<RhodesHomePlayer>().NotifyFirstVoice();
                }
                else StopAudio();
            }
            catch (Exception ex)
            {
                StopAudio();
                if (ex is not OperationCanceledException) Warn(ex);
            }
        }
        if (voice != null)
        {
            if (!Playing) StopAudio();
            else voice.Volume = volume;
        }
        if (pending == null && Elapsed >= duration && !Playing) Stop();
    }

    private static void StopAudio()
    {
        cancel?.Cancel();
        cancel?.Dispose();
        cancel = null;
        pending = null;
        voice?.Stop();
        voice?.Dispose();
        voice = null;
        sound?.Dispose();
        sound = null;
    }

    internal static void Stop()
    {
        StopAudio();
        subtitle = null;
        Speaker = 0;
        duration = 0;
    }

    internal static void Reset()
    {
        Stop();
        clips = null;
        bankOwner = 0;
    }
}
