using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using YARG.Core.Audio;
using YARG.Core.Song;
using YARG.Menu.Persistent;
using YARG.Settings;

namespace YargTourMode.Core
{
    /// <summary>
    /// Manages asynchronous song audio previews using YARG's native PreviewContext
    /// with debounced switching and safe cancellation/disposal.
    /// </summary>
    public static class SongPreviewPlayer
    {
        private const double PreviewDelaySeconds = 0.35;
        private const double PreviewFadeDuration = 1.25;

        private static readonly FieldInfo MusicPlayerLockField =
            AccessTools.Field(typeof(MusicPlayer), "_lock");
        private static readonly FieldInfo MusicPlayerMixerField =
            AccessTools.Field(typeof(MusicPlayer), "_mixer");
        private static readonly FieldInfo MusicPlayerCurrentTaskField =
            AccessTools.Field(typeof(MusicPlayer), "_current");

        private static CancellationTokenSource _previewCts;
        private static PreviewContext _previewContext;
        private static string _currentSongHash;

        public static void PlayPreview(SongEntry entry, float speed = 1.0f)
        {
            if (TourRunManager.IsTourGameplayActive)
            {
                Stop();
                return;
            }

            if (entry == null)
            {
                Stop();
                return;
            }

            string hash = Convert.ToBase64String(entry.Hash.HashBytes);
            if (hash == _currentSongHash && _previewCts != null && !_previewCts.IsCancellationRequested)
                return;

            Stop();

            float volume = 0.8f;
            try
            {
                if (SettingsManager.Settings?.PreviewVolume != null)
                    volume = SettingsManager.Settings.PreviewVolume.Value;
            }
            catch
            {
                // Fallback to default preview volume if settings are unavailable
            }

            if (volume <= 0.001f)
                return;

            _currentSongHash = hash;
            var cts = new CancellationTokenSource();
            var token = cts.Token;
            _previewCts = cts;

            StartPreviewAsync(entry, volume, speed, cts, token);
        }

        private static async void StartPreviewAsync(
            SongEntry entry,
            float volume,
            float speed,
            CancellationTokenSource cts,
            CancellationToken token)
        {
            PreviewContext ctx = null;
            try
            {
                ctx = await PreviewContext.Create(
                    entry,
                    volume,
                    speed,
                    PreviewDelaySeconds,
                    PreviewFadeDuration,
                    token);

                if (ctx == null)
                    return;

                if (!ReferenceEquals(_previewCts, cts) || token.IsCancellationRequested || TourRunManager.IsTourGameplayActive)
                {
                    ctx.Dispose();
                    ctx = null;
                    return;
                }

                _previewContext = ctx;
                ctx = null;
            }
            catch (OperationCanceledException)
            {
                // Expected when user switches cards or leaves the menu quickly
            }
            catch (Exception ex)
            {
                TourPlugin.LogDebug($"Song preview failed for '{entry.Name}': {ex.Message}");
            }
            finally
            {
                if (ctx != null)
                {
                    try { ctx.Dispose(); } catch { }
                }
            }
        }

        public static void StopMenuMusicPlayer()
        {
            try
            {
                var mp = HelpBar.Instance != null ? HelpBar.Instance.MusicPlayer : null;
                if (mp == null)
                    return;

                if (mp.gameObject.activeSelf)
                    mp.gameObject.SetActive(false);

                object lockObj = MusicPlayerLockField?.GetValue(mp);
                if (lockObj != null)
                {
                    lock (lockObj)
                    {
                        DisposeMenuMusicPlayerMixer(mp);
                    }
                }
                else
                {
                    DisposeMenuMusicPlayerMixer(mp);
                }
            }
            catch (Exception ex)
            {
                TourPlugin.LogDebug($"StopMenuMusicPlayer ignored error: {ex.Message}");
            }
        }

        private static void DisposeMenuMusicPlayerMixer(MusicPlayer mp)
        {
            // Clearing _current causes any in-flight NextSong() load to dispose its StemMixer upon completion
            MusicPlayerCurrentTaskField?.SetValue(null, null);

            if (MusicPlayerMixerField?.GetValue(mp) is StemMixer mixer)
            {
                try
                {
                    mixer.Dispose();
                }
                catch
                {
                    // Ignore disposal errors
                }

                MusicPlayerMixerField.SetValue(mp, null);
            }
        }

        public static void Stop()
        {
            _currentSongHash = null;

            if (_previewCts != null)
            {
                try
                {
                    _previewCts.Cancel();
                    _previewCts.Dispose();
                }
                catch
                {
                    // Ignore disposal race
                }
                _previewCts = null;
            }

            if (_previewContext != null)
            {
                try
                {
                    _previewContext.Dispose();
                }
                catch
                {
                    // Ignore disposal error if BASS already unloaded
                }
                _previewContext = null;
            }
        }
    }
}
