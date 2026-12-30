using UnityEngine;
using UnityEngine.UI;

public class Portal : MonoBehaviour
{
    Transform player;
    [SerializeField] Transform p1;
    [SerializeField] Transform p2;

    public float portalLastUsed = -1f;
    public readonly float portalCooldown = 1f;

    bool teleporting = false;
    bool readyToTeleport = true;

    private void OnTriggerStay2D(Collider2D collision)
    {
        // don't tp if already tp'ing
        if (teleporting || !readyToTeleport)
            return;

        // only do something for player collisions
        if (collision.gameObject.layer != (int)Layers.Player)
            return;

        // check cooldown
        if (portalLastUsed + portalCooldown >= Time.time)
            return;

        player = player != null ? player : GameObject.Find("Player").transform;

        float distToP1 = (p1.position - player.position).magnitude;
        float distToP2 = (p2.position - player.position).magnitude;

        Vector2 tpLocation = distToP1 < distToP2 ? p2.position : p1.position;

        player.position = tpLocation;
        portalLastUsed = Time.time;

        teleporting = true;
        readyToTeleport = false;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (teleporting)
        {
            teleporting = false;
            return;
        }

        readyToTeleport = true;
    }
}
