using UnityEngine;

// Инспектор пешком. Нужен CharacterController. Ходьба на тех же кнопках, что и руль.
[RequireComponent(typeof(CharacterController))]
public class OfficerWalk : MonoBehaviour
{
    public float speed = 3.5f, turn = 120f;
    CharacterController cc;

    void Awake() { cc = GetComponent<CharacterController>(); }

    void Update()
    {
        if (OfficerRig.Instance != null && OfficerRig.Instance.Locked) { cc.SimpleMove(Vector3.zero); return; }
        float f = Mathf.Clamp(TouchInput.Throttle + Input.GetAxis("Vertical"), -1f, 1f);
        float t = Mathf.Clamp(TouchInput.Steer + Input.GetAxis("Horizontal"), -1f, 1f);
        transform.Rotate(0, t * turn * Time.deltaTime, 0);
        cc.SimpleMove(transform.forward * f * speed);
    }

    public void Teleport(Vector3 pos, Quaternion rot)
    {
        if (!cc) cc = GetComponent<CharacterController>();
        cc.enabled = false;
        transform.SetPositionAndRotation(pos, rot);
        cc.enabled = true;
    }
}
