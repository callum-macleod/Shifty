using UnityEngine;

public class Enemy : MonoBehaviour
{

    bool alive = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public bool Die()
    {
        if (!alive) return false;
        
        alive = false;
        gameObject.SetActive(false);
        Destroy(gameObject, 0.5f);
        
        return true;
    }
}
