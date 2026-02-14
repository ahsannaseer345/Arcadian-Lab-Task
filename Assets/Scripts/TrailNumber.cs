using TMPro;
using UnityEngine;

public class TrailNumber : MonoBehaviour
{
    public TMP_Text text;

    public void SetValue(int value)
    {
        text.text = value.ToString();
    }
}
