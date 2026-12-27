using UnityEngine;

// Shows coin count and current weight in the top-left corner, every frame.
// Put it on any object in the scene (e.g. an empty "HUD" object).
public class JP_HUD : MonoBehaviour
{
    [SerializeField] private Rigidbody player;          // empty -> found by "Player" tag
    [SerializeField] private float normalMass = 1f;     // same value as on the jumppads
    [SerializeField] private int fontSize = 28;

    private GUIStyle style;
    private GUIStyle shadow;

    private void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                player = p.GetComponentInParent<Rigidbody>();
                if (player == null) player = p.GetComponentInChildren<Rigidbody>();
            }
        }
    }

    private int CoinCount()
    {
        // carried coins are Cargo objects held under the player
        return player.GetComponentsInChildren<Cargo>().Length;
    }

    private float Weight()
    {
        float mass = player.mass;
        JP_Special_Carry special = player.GetComponent<JP_Special_Carry>();
        if (special != null)
        {
            float stacked = special.StackedMass(normalMass);
            if (stacked >= 0f) mass = stacked;
        }
        return mass;
    }

    private void OnGUI()
    {
        if (player == null) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white;
            shadow = new GUIStyle(style);
            shadow.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
        }

        string text = "Coin: " + CoinCount() + "\nWeigth: " + Weight().ToString("0.0");

        Rect r = new Rect(20, 20, 400, fontSize * 3);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, shadow);   // gölge, her zeminde okunsun
        GUI.Label(r, text, style);
    }
}
