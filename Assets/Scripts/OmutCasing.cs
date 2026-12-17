using UnityEngine;

// One pooled rigidbody. The range consumes the first impact after the
// physics step so a shallow-water entry takes precedence over a clink.
public sealed class OmutCasing : MonoBehaviour {
    public Rigidbody body;
    public bool contact, landed, supported;
    public float age;
    void OnCollisionStay(Collision collision){
        supported=collision.contactCount>0&&collision.GetContact(0).normal.y>.75f;
    }
    void OnCollisionEnter(){contact=true;}
}
