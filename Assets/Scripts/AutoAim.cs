using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class AutoAim : MonoBehaviour
{
    [SerializeField] Transform radius;
    [SerializeField] Transform aimIndicator;

    public Vector3 Aim { get; private set; }
    public bool HasTarget = false;

    float startWidth;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        startWidth = aimIndicator.localScale.y;
    }

    // Update is called once per frame
    void Update()
    {
        Collider2D[] nearbyEnemies = Physics2D.OverlapCircleAll(transform.position, radius.lossyScale.x / 2, Utils.LayerToLayerMask(Layers.Enemy));

        var target = nearbyEnemies.Select(e => new { transform = e.transform, distance = e.transform.position - transform.position})
                .OrderBy(e => e.distance.magnitude).FirstOrDefault();

        if (target == null)
        {
            aimIndicator.gameObject.SetActive(false);
            radius.GetComponent<SpriteRenderer>().color = radius.GetComponent<SpriteRenderer>().color.WithAlpha(0.03f);
            HasTarget = false;
            return;
        }

        HasTarget = true;

        Aim = target.distance;
        aimIndicator.gameObject.SetActive(Aim.magnitude < radius.localScale.x / 2f);
        float newAlpha = Aim.magnitude > radius.localScale.x / 2f
            ? 0.03f : 0.015f;
        radius.GetComponent<SpriteRenderer>().color = radius.GetComponent<SpriteRenderer>().color.WithAlpha(newAlpha);

        //print(Aim + " " + transform.right);

        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.forward);
        Vector3 aim = Vector3.ProjectOnPlane(Aim, Vector3.forward);

        var angleDiff = Vector3.SignedAngle(right, aim, Vector3.forward);
        var rotation = Quaternion.AngleAxis(angleDiff, Vector3.forward);

        transform.right = rotation * transform.right;

        aimIndicator.localScale = new Vector3(Aim.magnitude * 0.5f, startWidth, 1);
        Vector3 aimIndicatorLength = Vector3.right * Aim.magnitude / 2f;
        aimIndicator.localPosition = aimIndicatorLength - 0.5f * aimIndicatorLength;



        //transform.right = Aim;

        //aimIndicator.localScale = new Vector3(Aim.magnitude/* * 0.7f*/, startWidth, 1);
        //Vector3 aimIndicatorLength = Vector3.right * Aim.magnitude / 2f;
        //aimIndicator.localPosition = aimIndicatorLength /*- 0.3f * aimIndicatorLength*/;
    }
}
