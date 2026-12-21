using System.Collections.Generic;
using UnityEngine;

/// <summary>Shares grounded positions for the tagged players with the grass shader.</summary>
public sealed class GrassPlayerBend : MonoBehaviour
{
    [Min(0.1f)] public float radius = 1.35f;
    [Range(0f, 1.5f)] public float strength = 1.5f;

    private static readonly int PlayerPositionsId = Shader.PropertyToID("_GrassPlayerPositions");
    private static readonly int PlayerCountId = Shader.PropertyToID("_GrassPlayerCount");
    private static readonly int BendRadiusId = Shader.PropertyToID("_GrassBendRadius");
    private static readonly int BendStrengthId = Shader.PropertyToID("_GrassBendStrength");
    private static readonly int BladeBoundsId = Shader.PropertyToID("_GrassBladeBounds");

    private sealed class PlayerTarget
    {
        public Transform transform;
        public PlayerMovment movement;
    }

    private readonly List<PlayerTarget> players = new List<PlayerTarget>(2);
    private readonly Vector4[] playerPositions = new Vector4[2];

    private void Awake()
    {
        CacheTaggedPlayers();
        GrassGPUInstancer instancer = FindObjectOfType<GrassGPUInstancer>();
        if (instancer != null && instancer.grassMesh != null)
        {
            Bounds bounds = instancer.grassMesh.bounds;
            Shader.SetGlobalVector(BladeBoundsId, new Vector4(bounds.min.y, bounds.size.y, 0f, 0f));
        }
        else
        {
            Shader.SetGlobalVector(BladeBoundsId, new Vector4(0f, 0.6f, 0f, 0f));
        }
    }

    private void LateUpdate()
    {
        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (players[i].transform == null || !players[i].transform.gameObject.activeInHierarchy)
                players.RemoveAt(i);
        }
        if (players.Count == 0)
            CacheTaggedPlayers();

        int count = Mathf.Min(players.Count, playerPositions.Length);
        for (int i = 0; i < count; i++)
        {
            PlayerTarget target = players[i];
            Vector3 position = target.transform.position;
            bool grounded = target.movement == null ||
                            (target.movement.isGrounded && !target.movement.isJumping);
            playerPositions[i] = new Vector4(position.x, position.y, position.z, grounded ? 1f : 0f);
        }
        for (int i = count; i < playerPositions.Length; i++)
            playerPositions[i] = Vector4.zero;

        Shader.SetGlobalVectorArray(PlayerPositionsId, playerPositions);
        Shader.SetGlobalInt(PlayerCountId, count);
        Shader.SetGlobalFloat(BendRadiusId, radius);
        Shader.SetGlobalFloat(BendStrengthId, strength);
    }

    private void CacheTaggedPlayers()
    {
        players.Clear();
        PlayerMovment fallbackMovement = FindObjectOfType<PlayerMovment>();
        AddTaggedPlayers("Player", fallbackMovement);
        AddTaggedPlayers("НашИгрок", fallbackMovement);

        if (players.Count == 0 && Camera.main != null)
            players.Add(new PlayerTarget { transform = Camera.main.transform, movement = fallbackMovement });
    }

    private void AddTaggedPlayers(string playerTag, PlayerMovment fallbackMovement)
    {
        try
        {
            GameObject[] tagged = GameObject.FindGameObjectsWithTag(playerTag);
            for (int i = 0; i < tagged.Length && players.Count < playerPositions.Length; i++)
            {
                if (tagged[i] == null || players.Exists(p => p.transform == tagged[i].transform))
                    continue;

                PlayerMovment movement = tagged[i].GetComponent<PlayerMovment>();
                if (movement == null) movement = tagged[i].GetComponentInParent<PlayerMovment>();
                if (movement == null) movement = tagged[i].GetComponentInChildren<PlayerMovment>(true);
                if (movement == null) movement = fallbackMovement;

                players.Add(new PlayerTarget { transform = tagged[i].transform, movement = movement });
            }
        }
        catch (UnityException)
        {
            // A missing tag should not disable the grass shader.
        }
    }

    private void OnDisable()
    {
        Shader.SetGlobalInt(PlayerCountId, 0);
        Shader.SetGlobalFloat(BendStrengthId, 0f);
    }
}
