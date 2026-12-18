using System.IO;
using System.Media;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Services;

/// <summary>
/// Проигрывает короткие PCM WAV-тоны через System.Media.SoundPlayer.
/// Тона генерируются в MemoryStream; учёт AppConfig.SoundsEnabled и AppConfig.SoundEvents.
/// </summary>
public sealed class SoundService : ISoundService
{
    private const int SampleRate = 22050;
    private const int DurationMs = 120;

    private static readonly Dictionary<SoundEventType, int> Frequencies = new()
    {
        [SoundEventType.AutoSwitch] = 880,
        [SoundEventType.ManualConvert] = 660,
        [SoundEventType.LayoutChanged] = 440,
        [SoundEventType.TypoFix] = 550,
        [SoundEventType.KeyPress] = 330
    };

    private readonly AppConfig _config;

    public SoundService(AppConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public void Play(SoundEventType eventType)
    {
        if (!_config.SoundsEnabled)
        {
            return;
        }

        if (_config.SoundEvents.TryGetValue(eventType, out var enabled) && !enabled)
        {
            return;
        }

        try
        {
            var frequency = Frequencies.GetValueOrDefault(eventType, 660);
            using var stream = CreateToneWav(frequency, DurationMs);
            stream.Position = 0;
            using var player = new SoundPlayer(stream);
            player.Play();
        }
        catch
        {
            // Ошибки аудио не должны ронять приложение.
        }
    }

    /// <summary>
    /// Генерирует короткий WAV-тон (16-бит PCM, моно) в MemoryStream.
    /// </summary>
    internal static MemoryStream CreateToneWav(int frequencyHz, int durationMs)
    {
        var sampleCount = SampleRate * durationMs / 1000;
        var stream = new MemoryStream(44 + sampleCount * 2);
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);

        // RIFF-заголовок WAV
        writer.Write(new[] { 'R', 'I', 'F', 'F' });
        writer.Write(36 + sampleCount * 2);
        writer.Write(new[] { 'W', 'A', 'V', 'E' });
        writer.Write(new[] { 'f', 'm', 't', ' ' });
        writer.Write(16); // размер fmt-чанка
        writer.Write((short)1); // PCM
        writer.Write((short)1); // моно
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2); // byte rate
        writer.Write((short)2); // block align
        writer.Write((short)16); // бит на образец
        writer.Write(new[] { 'd', 'a', 't', 'a' });
        writer.Write(sampleCount * 2);

        // Данные: синусоидный тон с затуханием, чтобы избежать щелчков
        var amplitude = short.MaxValue * 0.4;
        for (var i = 0; i < sampleCount; i++)
        {
            var envelope = 1.0 - (double)i / sampleCount;
            var sample = (short)(amplitude * envelope *
                Math.Sin(2.0 * Math.PI * frequencyHz * i / SampleRate));
            writer.Write(sample);
        }

        writer.Flush();
        return stream;
    }
}