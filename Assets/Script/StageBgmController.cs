using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class StageBgmController : MonoBehaviour
{
    [Serializable]
    private struct Stage
    {
        public Transform bottom;
        public AudioClip music;
    }

    [SerializeField] private Transform player;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private Stage[] stages;

    [SerializeField, Min(0f)] private float crossfadeSeconds = 0.5f;

    private sealed class Voice
    {
        public AudioSource audio;
        public float startVolume;
    }

    private readonly List<Voice> voices = new List<Voice>();
    private Voice incoming;
    private float musicVolume;
    private float elapsed;
    private bool fading;
    private int current = -1;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[32];

    private void Awake()
    {
        AudioSource source = GetComponent<AudioSource>();
        musicVolume = source.volume;
        voices.Add(new Voice { audio = source });
        source.playOnAwake = false;
        source.Stop();
        source.loop = true;
        source.spatialBlend = 0f;
        if (player != null && playerBody == null)
            playerBody = player.GetComponentInParent<Rigidbody2D>();

        if (player == null || playerBody == null || groundLayers.value == 0 ||
            stages == null || stages.Length == 0)
        {
            DisableWithError("Assign Player, its Rigidbody2D, Ground Layers and Stages.");
            return;
        }

        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i].bottom == null || stages[i].music == null ||
                (i > 0 && stages[i].bottom.position.y <= stages[i - 1].bottom.position.y))
            {
                DisableWithError("Assign each stage bottom and clip in ascending height order.");
                return;
            }
        }
    }

    private void LateUpdate()
    {
        int next = stages.Length - 1;
        while (next > 0 && player.position.y < stages[next].bottom.position.y)
            next--;

        if (next != current && (next > current || IsGrounded()))
            StartTrack(next);

        if (!fading)
            return;

        elapsed += Time.unscaledDeltaTime;
        float t = crossfadeSeconds > 0f ? Mathf.Clamp01(elapsed / crossfadeSeconds) : 1f;
        foreach (Voice voice in voices)
        {
            float endVolume = voice == incoming ? musicVolume : 0f;
            voice.audio.volume = Mathf.Lerp(voice.startVolume, endVolume, t);
            if (t >= 1f && voice != incoming && voice.audio.isPlaying)
                voice.audio.Stop();
        }
        fading = t < 1f;
    }

    private void StartTrack(int next)
    {
        bool first = current < 0;
        current = next;
        incoming = null;
        foreach (Voice voice in voices)
        {
            voice.startVolume = voice.audio.volume;
            if (!voice.audio.isPlaying && incoming == null)
                incoming = voice;
        }

        if (incoming == null)
        {
            AudioSource template = voices[0].audio;
            AudioSource extra = gameObject.AddComponent<AudioSource>();
            extra.playOnAwake = false;
            extra.loop = true;
            extra.spatialBlend = 0f;
            extra.outputAudioMixerGroup = template.outputAudioMixerGroup;
            extra.mute = template.mute;
            extra.pitch = template.pitch;
            extra.priority = template.priority;
            incoming = new Voice { audio = extra };
            voices.Add(incoming);
        }

        incoming.startVolume = first ? musicVolume : 0f;
        incoming.audio.volume = incoming.startVolume;
        incoming.audio.clip = stages[next].music;
        incoming.audio.time = 0f;
        incoming.audio.Play();
        elapsed = 0f;
        fading = !first;
    }

    private bool IsGrounded()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayers);
        filter.useTriggers = false;
        int count = playerBody.GetContacts(filter, contacts);
        for (int i = 0; i < count; i++)
        {
            if (contacts[i].normal.y > 0.5f)
                return true;
        }
        return false;
    }

    private void DisableWithError(string message)
    {
        Debug.LogError(message, this);
        enabled = false;
    }
}
