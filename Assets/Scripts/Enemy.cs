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

    GameMgr _gameMgr;
    GameMgr gameMgr
    {
        get
        {
            if (_gameMgr == null)
                _gameMgr = GameObject.Find("GameMgr").GetComponent<GameMgr>();
            return _gameMgr;
        }
    }

    bool alive = true;

    public bool Die()
    {
        if (!alive) return false;
        
        alive = false;
        gameObject.SetActive(false);
        //Invoke(nameof(Disable), 0.5f);

        playerMov.BlinkReset();
        gameMgr.DropSeconds(5f);

        return true;
    }

    private void Disable()
    {
        gameObject.SetActive(true);
    }

    public void Revive()
    {
        gameObject.SetActive(true);
        alive = true;
    }
}
