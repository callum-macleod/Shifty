using UnityEngine;
using UnityEngine.InputSystem;
using static Unity.Collections.AllocatorManager;
using UnityEngine.Rendering.LookDev;
using TMPro;
using System;
using UnityEngine.UIElements;

public class GameMgr : MonoBehaviour
{
    [SerializeField] InputActionReference start;
    [SerializeField] Transform startPos;
    [SerializeField] TextMeshProUGUI timer;
    PlayerMovement player;
    float timeOfStart = 0f;
    bool started = false;
    bool waitForMovement = true;

    private void OnEnable()
    {
        start.action.started += DoStartReq;
        player = player != null ? player : GameObject.Find("Player").GetComponent<PlayerMovement>();
        timer.text = "Move to start";
    }

    void DoStartReq(InputAction.CallbackContext ctx) => DoStart();

    private void DoStart()
    {
        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            enemy.Revive();
        };

        FindFirstObjectByType<EnergyMeter>().AddBlinkCharge();
        FindFirstObjectByType<EnergyMeter>().AddBlinkCharge();
        FindFirstObjectByType<EnergyMeter>().ResetCooldown();
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector3.zero;

        player.transform.position = startPos.position;
        waitForMovement = true;
        started = false;
        timer.text = "Move to start";
    }

    private void Update()
    {
        if (waitForMovement) WaitForMovement();

        if (started)
        {
            TimeSpan ts = TimeSpan.FromSeconds(Time.time - timeOfStart);
            timer.text = (ts < TimeSpan.Zero ? "-" : "") + ts.ToString("m\\:ss\\:fff");
        }
    }

    void WaitForMovement()
    {
        if (player.MvmtInput.magnitude > 0)
        {
            started = true;
            timeOfStart = Time.time;
            waitForMovement = false;
        }
    }

    public void DropSeconds(float s)
    {
        timeOfStart += s;
    }
}
