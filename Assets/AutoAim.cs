using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class AutoAim : MonoBehaviour
{
    [SerializeField] Transform radius;
    [SerializeField] Transform aimIndicator;

    public Vector3 Aim { get; private set; }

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

        Aim = nearbyEnemies.Select(e => e.transform.position - transform.position)
                .OrderBy(vec => vec.magnitude).FirstOrDefault();

        print(Aim.magnitude > 0);

        radius.gameObject.SetActive(Aim.magnitude == 0);
        aimIndicator.gameObject.SetActive(Aim.magnitude > 0);

        transform.right = Aim;

        aimIndicator.localScale = new Vector3(Aim.magnitude, startWidth, 1);
        aimIndicator.localPosition = Vector3.right * Aim.magnitude / 2f;
    }
}
