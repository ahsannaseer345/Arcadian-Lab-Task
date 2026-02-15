using TMPro;
using UnityEngine;

public class NumberPickup : MonoBehaviour
{
    public int value;
    public TMP_Text text;

    // Dark variants of common colors: green, pink (dark magenta), blue, red, orange
    private static readonly Color[] darkPalette = new Color[]
    {
        new Color32(0, 100, 0, 255),    // dark green
        new Color32(139, 0, 86, 255),   // dark pink / magenta
        new Color32(0, 0, 139, 255),    // dark blue
        new Color32(139, 0, 0, 255),    // dark red
        new Color32(255, 140, 0, 255)   // dark orange
    };

    void Start()
    {
        if (text != null)
        {
            text.text = value.ToString();
            text.color = GetRandomDarkColor();
        }
    }

    Color GetRandomDarkColor()
    {
        return darkPalette[Random.Range(0, darkPalette.Length)];
    }

    void OnTriggerEnter(Collider other)
    {
        NumberHead head = other.GetComponent<NumberHead>();
        if (head != null)
        {
            head.AddNumber(value);
            Destroy(gameObject);
        }
    }
}
