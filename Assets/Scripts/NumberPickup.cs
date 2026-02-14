using TMPro;
using UnityEngine;

public class NumberPickup : MonoBehaviour
{
    public int value;
    public TMP_Text text;
    public ParticleSystem pickupEffect;

    void Start()
    {
        text.text = value.ToString();
    }

    void OnTriggerEnter(Collider other)
    {
        NumberHead head = other.GetComponent<NumberHead>();
        if (head != null)
        {
            head.AddNumber(value);
            if (pickupEffect) Instantiate(pickupEffect, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
