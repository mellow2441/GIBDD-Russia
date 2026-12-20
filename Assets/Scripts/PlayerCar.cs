using UnityEngine;

// Аркадное управление машиной ДПС. Нужны Rigidbody (mass ~1400) и BoxCollider.
[RequireComponent(typeof(Rigidbody))]
public class PlayerCar : MonoBehaviour
{
    public float power = 9000f, maxSpeed = 30f, turnSpeed = 75f, grip = 6f;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, -0.6f, 0);
        rb.drag = 0.4f; rb.angularDrag = 3f;
    }

    void FixedUpdate()
    {
        float thr = TouchInput.Throttle + Input.GetAxis("Vertical");
        float st = TouchInput.Steer + Input.GetAxis("Horizontal");
        thr = Mathf.Clamp(thr, -1f, 1f); st = Mathf.Clamp(st, -1f, 1f);

        // В Unity 6 используйте rb.linearVelocity вместо rb.velocity
        Vector3 v = rb.velocity;
        float fwd = Vector3.Dot(v, transform.forward);

        if (fwd < maxSpeed && fwd > -8f) rb.AddForce(transform.forward * thr * power);
        // тормоз
        if (thr * fwd < 0) rb.AddForce(-v.normalized * power * 0.6f);

        // поворот зависит от скорости
        float k = Mathf.Clamp(fwd / 6f, -1f, 1f);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0, st * turnSpeed * k * Time.fixedDeltaTime, 0));

        // убираем боковое скольжение
        Vector3 lat = Vector3.Project(v, transform.right);
        rb.AddForce(-lat * grip, ForceMode.Acceleration);
    }

    public float SpeedKmh { get { return rb.velocity.magnitude * 3.6f; } }
}
