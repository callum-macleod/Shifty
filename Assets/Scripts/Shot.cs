using UnityEngine;

public class Shot : MonoBehaviour
{
    float speed = 30f;

    Rigidbody2D _rb;
    Rigidbody2D rb
    {
        get
        {
            if (_rb == null)
                _rb = GetComponent<Rigidbody2D>();
            return _rb;
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb.linearVelocity = transform.right * speed;   
    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == (int)Layers.Enemy)
        {
            collision.gameObject.GetComponent<Enemy>().Die();
            Destroy(gameObject);
        }
        else if (collision.gameObject.layer != (int)Layers.Player)
        {
            Destroy(gameObject);
        }
    }
}
