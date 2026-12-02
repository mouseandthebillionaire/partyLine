using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BombDefuser : MonoBehaviour
{
    public GameObject instructionPrefab;
    public GameObject nodePrefab;
    public float instructionSpacing = 50f;
    public float gameLength = 20f;

    // 1 means a simulated player never misses.
    [Range(0f, 1f)]
    public float playerAccuracy = 0.9f;

    // keyNames: 0-9, then * (10) and # (11).
    const int keyCount = 12;

    Instruction[] rows;
    bool failed;
    bool ended;

    // #444444
    static readonly Color doneColor = new Color(68f / 255f, 68f / 255f, 68f / 255f);
    static Sprite wireSprite;

    public bool Failed => failed;

    void Start()
    {
        CreateInstructions();
        CreateNodes();
        DrawWires();

        if (MinigameManager.S != null)
        {
            MinigameManager.S.StartTimer(gameLength, () => Finish(false));
            MinigameManager.S.HideInputDisplay();
        }
    }

    void Update()
    {
        if (ended) return;

        if (!failed && rows != null && PhoneInputManager.S != null && GlobalVariables.S != null)
        {
            int index = NextIndex();
            if (index >= 0)
            {
                int phones = GlobalVariables.S.numPhones;
                for (int phone = 0; phone < phones; phone++)
                {
                    if (!GlobalVariables.S.IsLoggedIn(phone)) continue;

                    int pressed = PressedKey(phone);
                    if (pressed < 0) continue;

                    if (phone != rows[index].phone || pressed != rows[index].key)
                    {
                        Fail();
                        break;
                    }

                    rows[index].done = true;
                    GrayOut(rows[index]);
                    Cut(rows[index]);
                    break;
                }
            }
        }

        if (rows != null && rows.Length > 0 && NextIndex() < 0)
            Finish(true);
    }

    void Finish(bool won)
    {
        if (ended || MinigameManager.S == null) return;
        ended = true;
        MinigameManager.S.StopTimer();
        MinigameManager.S.AnnounceWinner(won ? "YOU WIN" : "BOOM");
    }

    // The list is one sequence. -1 once every row is done.
    public int NextPhone()
    {
        int index = NextIndex();
        return index < 0 ? -1 : rows[index].phone;
    }

    public int NextKey()
    {
        int index = NextIndex();
        return index < 0 ? -1 : rows[index].key;
    }

    int NextIndex()
    {
        if (rows == null) return -1;
        for (int i = 0; i < rows.Length; i++)
        {
            if (!rows[i].done) return i;
        }
        return -1;
    }

    static int PressedKey(int phone)
    {
        for (int key = 0; key < keyCount; key++)
        {
            if (PhoneInputManager.S.GetButtonDown(phone, key))
                return key;
        }
        return -1;
    }

    void Fail()
    {
        failed = true;
        int index = NextIndex();
        if (index >= 0 && rows[index].label != null)
            rows[index].label.color = new Color(0.75f, 0.08f, 0.08f);

        if (MinigameManager.S != null && MinigameManager.S.zilch != null)
            MinigameManager.S.zilch.Play();

        Finish(false);
    }

    public void CreateInstructions()
    {
        if (instructionPrefab == null || GlobalVariables.S == null) return;

        Transform parent = transform.Find("BombInstructions");
        if (parent == null) return;

        int phones = GlobalVariables.S.numPhones;
        int count = 0;
        for (int phone = 0; phone < phones; phone++)
            if (GlobalVariables.S.IsLoggedIn(phone))
                count += 2;
        if (count == 0) return;

        rows = new Instruction[count];
        int index = 0;
        for (int phone = 0; phone < phones; phone++)
        {
            if (!GlobalVariables.S.IsLoggedIn(phone)) continue;
            for (int n = 0; n < 2; n++)
            {
                rows[index].phone = phone;
                rows[index].key = Random.Range(0, keyCount);
                index++;
            }
        }

        Shuffle(rows);
        SeparateSamePhone(rows);

        // The assigned object lives in the scene, so use it as the first row.
        bool useSceneTemplate = instructionPrefab.scene.IsValid();
        for (int i = 0; i < rows.Length; i++)
        {
            GameObject go = (useSceneTemplate && i == 0)
                ? instructionPrefab
                : Instantiate(instructionPrefab, parent);

            go.transform.SetParent(parent, false);
            go.SetActive(true);
            Place(go, RowY(i, count));
            rows[i].view = go.transform as RectTransform;
            rows[i].label = SetLabel(go, "press " + GlobalVariables.S.keyNames[rows[i].key], GlobalVariables.S.phoneColors[rows[i].phone]);
        }
    }

    void CreateNodes()
    {
        if (nodePrefab == null || rows == null || rows.Length == 0) return;

        Transform parent = transform.Find("EndNodes");
        if (parent == null) return;

        int count = rows.Length;
        float[] slots = new float[count];
        for (int i = 0; i < count; i++)
            slots[i] = RowY(i, count);

        for (int i = count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            float swap = slots[i];
            slots[i] = slots[j];
            slots[j] = swap;
        }

        bool useSceneTemplate = nodePrefab.scene.IsValid();
        for (int i = 0; i < count; i++)
        {
            GameObject go = (useSceneTemplate && i == 0)
                ? nodePrefab
                : Instantiate(nodePrefab, parent);

            go.transform.SetParent(parent, false);
            go.SetActive(true);
            Place(go, slots[i]);
            rows[i].node = go.transform as RectTransform;
        }
    }

    void DrawWires()
    {
        if (rows == null || GlobalVariables.S == null) return;

        Canvas.ForceUpdateCanvases();

        var root = new GameObject("Wires").transform;
        root.SetParent(transform, false);

        Transform ends = transform.Find("EndNodes");
        if (ends != null)
            ends.SetAsLastSibling();

        var colors = GlobalVariables.S.phoneColors;
        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i].view == null || rows[i].node == null) continue;
            if ((uint)rows[i].phone >= (uint)colors.Length) continue;

            Vector3 from = TextEnd(rows[i].label, rows[i].view);
            Vector3 to = rows[i].node.TransformPoint(new Vector3(-rows[i].node.rect.width * 0.5f + 4f, 0f, 0f));
            rows[i].wire = DrawWire(root, from, to, colors[rows[i].phone]);
        }
    }

    static void Cut(Instruction row)
    {
        if (row.wire != null)
            Destroy(row.wire);
    }

    static Vector3 TextEnd(Graphic label, RectTransform view)
    {
        float width = view.rect.width * 0.45f;
        var text = label as Text;
        if (text != null && text.preferredWidth > 1f)
            width = text.preferredWidth;
        var tmp = label as TextMeshProUGUI;
        if (tmp != null && tmp.preferredWidth > 1f)
            width = tmp.preferredWidth;

        return view.TransformPoint(new Vector3(-view.rect.width * 0.5f + width + 8f, 0f, 0f));
    }

    // A cable leaves the words going right, sags, and arrives at the node from the left.
    static GameObject DrawWire(Transform root, Vector3 from, Vector3 to, Color color)
    {
        var wire = new GameObject("wire");
        wire.transform.SetParent(root, false);

        float dist = Vector3.Distance(from, to);
        float lead = Mathf.Clamp(dist * 0.34f, 40f, 220f);
        float sag = Random.Range(0.12f, 0.28f) * dist;

        Vector3 p1 = from + new Vector3(lead, Random.Range(-0.25f, 0.08f) * lead - sag * 0.25f, 0f);
        Vector3 p2 = to + new Vector3(-lead * Random.Range(0.75f, 1.15f), Random.Range(-0.45f, 0.05f) * lead - sag, 0f);

        int steps = Mathf.Clamp(Mathf.RoundToInt(dist / 16f), 16, 48);
        Vector3 prev = from;
        float seed = Random.Range(0f, 6f);
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 point = Cubic(from, p1, p2, to, t);
            float thickness = 7.5f + Mathf.Sin(t * 11f + seed) * 1.4f;
            Stamp(wire.transform, prev, point, color, thickness);

            Vector3 delta = point - prev;
            if (delta.sqrMagnitude > 0.0001f)
            {
                Vector3 lift = new Vector3(-delta.y, delta.x, 0f).normalized * 2.2f;
                Color sheen = Color.Lerp(color, Color.white, 0.55f);
                sheen.a = 0.9f;
                Stamp(wire.transform, prev + lift, point + lift, sheen, 2.4f);
            }

            prev = point;
        }

        return wire;
    }

    static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    static void Stamp(Transform root, Vector3 a, Vector3 b, Color color, float thickness)
    {
        var go = new GameObject("wire");
        go.transform.SetParent(root, false);
        var rect = go.AddComponent<RectTransform>();
        var image = go.AddComponent<Image>();
        image.sprite = WireSprite();
        image.color = color;
        image.raycastTarget = false;

        Vector3 delta = b - a;
        go.transform.position = (a + b) * 0.5f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

        float scale = Mathf.Max(0.0001f, go.transform.lossyScale.x);
        rect.sizeDelta = new Vector2(delta.magnitude / scale + 2f, thickness);
    }

    static Sprite WireSprite()
    {
        if (wireSprite != null) return wireSprite;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        wireSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return wireSprite;
    }

    struct Instruction
    {
        public int phone;
        public int key;
        public bool done;
        public Graphic label;
        public RectTransform view;
        public RectTransform node;
        public GameObject wire;
    }

    static void Shuffle(Instruction[] rows)
    {
        for (int i = rows.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Instruction swap = rows[i];
            rows[i] = rows[j];
            rows[j] = swap;
        }
    }

    // A shuffled list can still put one phone's rows together. Trade those with a later row.
    static void SeparateSamePhone(Instruction[] rows)
    {
        for (int i = 1; i < rows.Length; i++)
        {
            if (rows[i].phone != rows[i - 1].phone) continue;

            for (int j = i + 1; j < rows.Length; j++)
            {
                if (rows[j].phone == rows[i].phone) continue;

                Instruction atI = rows[i];
                Instruction atJ = rows[j];
                rows[i] = atJ;
                rows[j] = atI;
                if (!AdjacentSame(rows, i) && !AdjacentSame(rows, j))
                    break;

                rows[i] = atI;
                rows[j] = atJ;
            }
        }
    }

    static bool AdjacentSame(Instruction[] rows, int i)
    {
        if (i > 0 && rows[i].phone == rows[i - 1].phone) return true;
        return i + 1 < rows.Length && rows[i].phone == rows[i + 1].phone;
    }

    // Top to bottom, with the stack centered on the parent.
    // One row sits at 0. An even count straddles 0, so rows 6 and 7 of 12 are at +25 and -25.
    float RowY(int index, int count)
    {
        return (count - 1) * 0.5f * instructionSpacing - index * instructionSpacing;
    }

    static void Place(GameObject go, float y)
    {
        RectTransform rect = go.transform as RectTransform;
        if (rect != null)
        {
            Vector2 p = rect.anchoredPosition;
            p.y = y;
            rect.anchoredPosition = p;
            return;
        }

        Vector3 local = go.transform.localPosition;
        local.y = y;
        go.transform.localPosition = local;
    }

    static Graphic SetLabel(GameObject go, string label, Color color)
    {
        TextMeshProUGUI tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = label;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            return tmp;
        }

        Text text = go.GetComponentInChildren<Text>(true);
        if (text != null)
        {
            text.text = label;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        return null;
    }

    static void GrayOut(Instruction row)
    {
        if (row.label == null) return;
        row.label.color = doneColor;
    }

}
