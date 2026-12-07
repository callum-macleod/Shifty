using UnityEngine;

public class Enemy : MonoBehaviour
{
    PlayerMovement _playerMov;
    PlayerMovement playerMov
    {
        get
        {
            if (_playerMov == null)
                _playerMov = GameObject.Find("Player").GetComponent<PlayerMovement>();
            return _playerMov;
        }
    }

    bool alive = true;

    public bool Die()
    {
        if (!alive) return false;
        
        alive = false;
        gameObject.SetActive(false);
        Destroy(gameObject, 0.5f);

        playerMov.BlinkReset();

        return true;
    }
}
