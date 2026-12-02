using System;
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

    private AudioSource source;
    private int current = -1;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[32];

    private void Awake()
    {
        source = GetComponent<AudioSource>();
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

        if (next == current || (next < current && !IsGrounded()))
            return;

        current = next;
        source.clip = stages[next].music;
        source.time = 0f;
        source.Play();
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
