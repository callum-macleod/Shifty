using System.Linq;
using UnityEngine;

public class AutoAim : MonoBehaviour
{
    [SerializeField] GameObject radius;
    //public GameObject target {  get; private set; }
    public Vector3 Aim { get; private set; }

    Vector3 startScale;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        startScale = transform.localScale;
    }

    // Update is called once per frame
    void Update()
    {
        Collider2D[] nearbyEnemies = Physics2D.OverlapCircleAll(transform.position, radius.transform.lossyScale.x, Utils.LayerToLayerMask(Layers.Enemy));

        Aim = nearbyEnemies.Select(e => e.transform.position - transform.position)
                .OrderBy(vec => vec.magnitude).FirstOrDefault();

        transform.right = Aim;

        //float mag = Aim.magnitude > 0.1f ? 0.1f : startScale.magnitude;
        //transform.localScale = startScale * mag;
    }
}
