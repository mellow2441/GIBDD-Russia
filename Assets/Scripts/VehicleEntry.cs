using UnityEngine;

// Посадка/выход. При посадке появляются блок СГУ и управление машиной.
// Мигалки остаются включёнными, когда вы выходите из машины.
public class VehicleEntry : MonoBehaviour
{
    public PlayerCar car;
    public OfficerWalk officer;
    public CameraFollow cam;
    public GameObject sguPanel, carControls, walkControls, enterButton, exitButton;
    public float enterDistance = 4f;
    public Vector3 carCamOffset = new Vector3(0, 4.5f, -9f);
    public Vector3 walkCamOffset = new Vector3(0, 2.2f, -4f);

    bool inCar;

    void Start() { SetState(false); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F)) { if (inCar) Exit(); else Enter(); }
        if (!inCar && enterButton)
            enterButton.SetActive(Near());
    }

    bool Near()
    {
        return Vector3.Distance(officer.transform.position, car.transform.position) < enterDistance;
    }

    public void Enter() { if (!inCar && Near()) SetState(true); }

    public void Exit()
    {
        if (!inCar) return;
        Vector3 pos = car.transform.position - car.transform.right * 2.2f + Vector3.up * 0.2f;
        officer.Teleport(pos, car.transform.rotation);
        SetState(false);
    }

    void SetState(bool c)
    {
        inCar = c;
        car.enabled = c;
        var rbd = car.GetComponent<Rigidbody>();
        if (!c && rbd) { rbd.velocity = Vector3.zero; rbd.angularVelocity = Vector3.zero; }
        officer.gameObject.SetActive(!c);
        cam.SetTarget(c ? car.transform : officer.transform, c ? carCamOffset : walkCamOffset);
        if (sguPanel) sguPanel.SetActive(c);
        if (carControls) carControls.SetActive(c);
        if (walkControls) walkControls.SetActive(!c);
        if (exitButton) exitButton.SetActive(c);
        if (enterButton) enterButton.SetActive(false);
        TouchInput.Throttle = 0; TouchInput.Steer = 0;
    }
}
