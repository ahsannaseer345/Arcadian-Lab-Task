using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float forwardSpeed = 8f;
    public float horizontalSpeed = 10f;
    public float xLimit = 2.5f; // width of 3 lanes

    private Vector2 startTouch;
    private bool isDragging;

    void Update()
    {
        // Only allow movement if game has started and not complete
        if (GameManager.Instance == null || !GameManager.Instance.gameStarted || GameManager.Instance.levelComplete)
            return;

        // Auto forward
        transform.Translate(Vector3.forward * forwardSpeed * Time.deltaTime);

        HandleSwipe();
    }

    void HandleSwipe()
    {
        if (Input.GetMouseButtonDown(0))
        {
            startTouch = Input.mousePosition;
            isDragging = true;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (!isDragging) return;

        float deltaX = Input.mousePosition.x - startTouch.x;
        startTouch = Input.mousePosition;

        float moveX = deltaX / Screen.width * horizontalSpeed;
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + moveX, -xLimit, xLimit);
        transform.position = pos;
    }
}
