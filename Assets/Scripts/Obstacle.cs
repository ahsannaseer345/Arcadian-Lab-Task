using TMPro;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public TMP_Text text;
    public int removeCount = 2;

    void OnTriggerEnter(Collider other)
    {
        NumberHead head = other.GetComponent<NumberHead>();
        if (head != null)
        {
            //Debug.Log($"Hit obstacle! Removing {removeCount} segments.");
            head.RemoveTail(removeCount);
            Destroy(gameObject);
        }
    }
}
