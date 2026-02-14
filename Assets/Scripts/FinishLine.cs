using UnityEngine;

public class FinishLine : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<NumberHead>())
        {
            Debug.Log("Level Complete!");
            if (GameManager.Instance != null)
                GameManager.Instance.OnLevelComplete();
            else
                Time.timeScale = 0f; // fallback
        }
    }
}
