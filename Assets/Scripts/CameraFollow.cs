using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 4.5f, -9f);

    public void SetTarget(Transform t, Vector3 off) { target = t; offset = off; }

    void LateUpdate()
    {
        if (!target) return;
        Vector3 want = target.TransformPoint(offset);
        transform.position = Vector3.Lerp(transform.position, want, 5f * Time.deltaTime);
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}
