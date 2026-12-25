using System.Collections;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    [Header("Match Music")]
    public AudioClip[] matchTracks;

    private AudioSource currentSource;
    private Coroutine playlistCoroutine;
    private Coroutine transitionCoroutine;

    private void Awake()
    {
        sourceA.Stop();
        sourceB.Stop();
    }

    public void PlayPlaylist()
    {
        if (playlistCoroutine != null)
            StopCoroutine(playlistCoroutine);

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        playlistCoroutine = StartCoroutine(PlayPlaylistRoutine());
    }

    private IEnumerator PlayPlaylistRoutine()
    {
        int index = 0;
        while (matchTracks.Length > 0)
        {
            AudioClip track = matchTracks[index];
            AudioSource nextSource = currentSource == sourceA ? sourceB : sourceA;
            AudioSource previousSource = currentSource;

            nextSource.Stop();
            nextSource.clip = track;
            nextSource.volume = 0f;
            nextSource.loop = false;
            nextSource.Play();

            yield return StartCoroutine(CrossFade(nextSource, previousSource, 1f));

            if (previousSource != null && previousSource != nextSource)
                previousSource.Stop();

            currentSource = nextSource;
            yield return new WaitUntil(() => !nextSource.isPlaying);

            index = (index + 1) % matchTracks.Length;
        }
    }

    private IEnumerator CrossFade(AudioSource nextSource, AudioSource previousSource, float duration)
    {
        if (duration <= 0f)
        {
            nextSource.volume = 1f;
            if (previousSource != null)
                previousSource.volume = 0f;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            nextSource.volume = t;

            if (previousSource != null)
                previousSource.volume = 1f - t;

            yield return null;
        }

        nextSource.volume = 1f;
        if (previousSource != null)
            previousSource.volume = 0f;
    }

    public bool IsPlayingTrack(AudioClip track)
    {
        return track != null && ((sourceA.isPlaying && sourceA.clip == track) ||
             (sourceB.isPlaying && sourceB.clip == track));
    }

    public void SwitchMusic(AudioClip newTrack, float fadeDuration)
    {
        if (playlistCoroutine != null)
        {
            StopCoroutine(playlistCoroutine);
            playlistCoroutine = null;
        }

        if (transitionCoroutine != null)
            StopCoroutine(transitionCoroutine);

        transitionCoroutine = StartCoroutine(SwitchMusicRoutine(newTrack, fadeDuration));
    }

    private IEnumerator SwitchMusicRoutine(AudioClip newTrack, float duration)
    {
        duration = Mathf.Max(0f, duration);
        AudioSource nextSource = currentSource == sourceA ? sourceB : sourceA;

        nextSource.Stop();
        nextSource.clip = newTrack;
        nextSource.volume = 0f;
        nextSource.loop = true;
        nextSource.Play();

        AudioSource previousSource = currentSource;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            nextSource.volume = t;

            if (previousSource != null)
                previousSource.volume = 1f - t;

            yield return null;
        }

        if (previousSource != null)
            previousSource.Stop();

        nextSource.volume = 1f;
        currentSource = nextSource;
        transitionCoroutine = null;
    }
}