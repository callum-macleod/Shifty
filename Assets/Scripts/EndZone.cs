using System.Threading;
using UnityEngine;

public class EndZone : MonoBehaviour
{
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

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == (int)Layers.Player && collision.transform.root.TryGetComponent(out PlayerMovement mvm))
        {
            print(Time.time + "done!");
            gameMgr.Complete();
        }
    }
}
